using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using OpenIddict.Abstractions;
using SecureManagement.Api;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Identity;
using SecureManagement.Identity.Persistence;
using SecureManagement.Rooms.Domain;
using SecureManagement.Rooms.Persistence;
using SecureManagement.SharedKernel.Tenancy;

public class DevelopmentStartupTests
{
    [Theory]
    [InlineData("hotel", true)]
    [InlineData("hotel_test", false)]
    public void Local_startup_uses_selected_database_and_separate_roles(string database, bool layout)
    {
        using var app = new ConfigurationManager();
        app["ConnectionStrings:Rooms"] = $"Host=127.0.0.1;Port=55432;Database={database};Username=sm_hotel;Password=runtime";
        using var local = new ConfigurationManager
        {
            ["MIGRATION_PASSWORD"] = "migration",
            ["IDENTITY_PASSWORD"] = "identity",
            ["POSTGRES_PASSWORD"] = "provision",
            ["ClientSecret"] = "secret",
            ["ManagerA"] = "password"
        };
        using var setup = DevelopmentDatabase.Settings(app, local);
        var migration = new NpgsqlConnectionStringBuilder(setup.GetConnectionString("Migration"));
        Assert.Equal(database, migration.Database);
        Assert.Equal("sm_migrate", migration.Username);
        Assert.Equal("migration", migration.Password);
        Assert.Equal("sm_identity", new NpgsqlConnectionStringBuilder(setup.GetConnectionString("Identity")).Username);
        Assert.Equal("password", setup["Seed:ManagerA"]);
        Assert.Equal("secret", setup["Oidc:ClientSecret"]);
        Assert.Equal(layout, setup.GetValue<bool>("Seed:RoomLayout"));
        Assert.Null(app.GetConnectionString("Migration"));
        Assert.Null(app.GetConnectionString("Provisioning"));
        Assert.Null(app["Seed:ManagerA"]);
    }

    [Fact]
    public void Direct_launch_reads_local_files_and_honours_explicit_layout_opt_out()
    {
        var dir = Directory.CreateTempSubdirectory("sm-startup-");
        var root = dir.FullName;
        var staff = Path.Combine(root, ".local");
        Directory.CreateDirectory(staff);
        var solution = Path.Combine(root, "SecureManagement.slnx");
        var env = Path.Combine(root, ".env");
        var seeds = Path.Combine(staff, "staff.env");
        try
        {
            File.WriteAllText(solution, "");
            File.WriteAllText(env, "HOTEL_PASSWORD=sample+/=aA9!\nMIGRATION_PASSWORD=second");
            File.WriteAllText(seeds, "ClientSecret=third\nDesk=deskpass");
            using var app = new ConfigurationManager { ["Seed:RoomLayout"] = "false" };
            using var setup = DevelopmentDatabase.LoadSettings(app, staff);
            Assert.Equal("sample+/=aA9!", new NpgsqlConnectionStringBuilder(setup.GetConnectionString("Rooms")).Password);
            Assert.Equal("second", new NpgsqlConnectionStringBuilder(setup.GetConnectionString("Migration")).Password);
            Assert.Equal("third", setup["Oidc:ClientSecret"]);
            Assert.Equal("deskpass", setup["Seed:Desk"]);
            Assert.False(setup.GetValue<bool>("Seed:RoomLayout"));
        }
        finally
        {
            File.Delete(solution);
            File.Delete(env);
            File.Delete(seeds);
            Directory.Delete(staff);
            dir.Delete();
        }
    }

    private sealed record Tenant(Guid TenantId, Guid UserId) : ITenantContext;

    [Fact]
    public async Task Repeated_client_registration_keeps_one_confidential_web_client()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var database = Guid.NewGuid().ToString();
        services.AddDbContext<TokenDbContext>(options => options.UseInMemoryDatabase(database).UseOpenIddict());
        services.AddOpenIddict().AddCore(options => options.UseEntityFrameworkCore().UseDbContext<TokenDbContext>());
        await using var provider = services.BuildServiceProvider();
        var secret = Guid.NewGuid().ToString("N");

        for (var startup = 0; startup < 2; startup++)
        {
            await using var scope = provider.CreateAsyncScope();
            var manager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
            await IdentityModule.RegisterClientAsync(manager, secret);
        }

        await using var verification = provider.CreateAsyncScope();
        var clients = verification.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
        Assert.Equal(1, await clients.CountAsync());
        var client = await clients.FindByClientIdAsync(IdentityModule.ClientId);
        Assert.NotNull(client);
        Assert.Equal(OpenIddictConstants.ClientTypes.Confidential, await clients.GetClientTypeAsync(client));
        Assert.True(await clients.ValidateClientSecretAsync(client, secret));
        Assert.Contains(IdentityModule.Web + "signin-oidc", await clients.GetRedirectUrisAsync(client));
    }

    [Fact]
    public async Task Repeated_seed_preserves_existing_staff_permissions_and_room_ids()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var name = Guid.NewGuid().ToString();
        services.AddDbContext<StaffDbContext>(options => options.UseInMemoryDatabase(name)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        services.AddIdentityCore<Staff>().AddEntityFrameworkStores<StaffDbContext>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var staff = scope.ServiceProvider.GetRequiredService<StaffDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Staff>>();
        using var config = new ConfigurationManager();
        foreach (var key in new[] { "ManagerA", "ManagerB", "Viewer", "Desk", "Supervisor", "Inspector", "Worker", "WorkerTwo", "Maintenance" })
            config["Seed:" + key] = Guid.NewGuid().ToString("N") + "aA9!";
        await DevelopmentSeed.RunAsync(staff, users, config);
        var manager = (await users.FindByNameAsync("ManagerA"))!;
        var membership = await staff.Memberships.SingleAsync(x => x.UserId == manager.Id);
        membership.Role = HotelRole.Viewer;
        await staff.SaveChangesAsync();
        await DevelopmentSeed.RunAsync(staff, users, config);
        Assert.Equal(9, await staff.Users.CountAsync());
        Assert.Equal(2, await staff.Hotels.CountAsync());
        Assert.Equal(HotelRole.Viewer, (await staff.Memberships.AsNoTracking().SingleAsync(x => x.UserId == manager.Id)).Role);
        await using var inventory = new RoomsDbContext(new DbContextOptionsBuilder<RoomsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, new Tenant(membership.TenantId, manager.Id));
        await DevelopmentRoomSeed.PopulateAsync(inventory);
        var ids = await inventory.Rooms.Select(x => x.Id).OrderBy(id => id).ToArrayAsync();
        Assert.Equal(12, ids.Length);
        await DevelopmentRoomSeed.PopulateAsync(inventory);
        Assert.Equal(ids, await inventory.Rooms.Select(x => x.Id).OrderBy(id => id).ToArrayAsync());
        Assert.Equal(2, await inventory.Set<Floor>().CountAsync());
    }
}
