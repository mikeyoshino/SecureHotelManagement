using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OpenIddict.Abstractions;
using SecureManagement.Identity;
using SecureManagement.Identity.Persistence;
using SecureManagement.Infrastructure.Persistence;
using SecureManagement.Rooms.Persistence;

namespace SecureManagement.Api;

internal static class DevelopmentDatabase
{
    // Keep the setup credentials out of the configuration used by the running hosts.
    public static ConfigurationManager LoadSettings(IConfiguration app, string contentRoot)
    {
        using var local = new ConfigurationManager();
        var root = new DirectoryInfo(contentRoot);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "SecureManagement.slnx")))
            root = root.Parent;
        if (root != null)
        {
            // The default physical file provider excludes dot-prefixed files.
            foreach (var name in new[] { ".env", ".local/staff.env" })
            {
                var path = Path.Combine(root.FullName, name);
                if (!File.Exists(path)) continue;
                using var stream = File.OpenRead(path);
                local.AddIniStream(stream);
            }
        }
        return Settings(app, local);
    }

    internal static ConfigurationManager Settings(IConfiguration app, IConfiguration local)
    {
        var target = new NpgsqlConnectionStringBuilder(app.GetConnectionString("Rooms")
            ?? "Host=127.0.0.1;Port=55432;Database=hotel");
        string Connection(string name, string user, string passwordKey)
        {
            if (app.GetConnectionString(name) is { Length: > 0 } configured)
                return configured;
            return new NpgsqlConnectionStringBuilder
            {
                Host = target.Host,
                Port = target.Port,
                Database = target.Database,
                Username = user,
                Password = local[passwordKey],
                IncludeErrorDetail = false
            }.ConnectionString;
        }

        var setup = new ConfigurationManager
        {
            ["ConnectionStrings:Provisioning"] = Connection("Provisioning", "postgres", "POSTGRES_PASSWORD"),
            ["ConnectionStrings:Migration"] = Connection("Migration", "sm_migrate", "MIGRATION_PASSWORD"),
            ["ConnectionStrings:Rooms"] = Connection("Rooms", "sm_hotel", "HOTEL_PASSWORD"),
            ["ConnectionStrings:Identity"] = Connection("Identity", "sm_identity", "IDENTITY_PASSWORD"),
            ["Oidc:ClientSecret"] = app["Oidc:ClientSecret"] ?? local["ClientSecret"],
            ["Seed:RoomLayout"] = app["Seed:RoomLayout"] ?? (target.Database == "hotel").ToString()
        };
        if (target.Database == "hotel_test")
            setup["ConnectionStrings:AuditTest"] = Connection("AuditTest", "sm_observer", "OBSERVER_PASSWORD");
        foreach (var name in DevelopmentSeed.UserNames)
            setup["Seed:" + name] = app["Seed:" + name] ?? local[name];
        return setup;
    }

    public static async Task InitializeAsync(IServiceProvider services, IConfiguration setup)
    {
        var secret = setup["Oidc:ClientSecret"] ?? throw new InvalidOperationException(
            "Missing development credentials. Run ./scripts/Initialize-Local.ps1 -SecretsOnly first.");
        await ProvisioningDbContext.ApplyAsync(setup);

        // Only this disposable scope can use the migration connection.
        var migration = new NpgsqlConnectionStringBuilder(setup.GetConnectionString("Migration")) { Pooling = false };
        await using (var connection = new NpgsqlConnection(migration.ConnectionString))
        await using (var scope = services.CreateAsyncScope())
        {
            var sp = scope.ServiceProvider;
            DbContext[] contexts = [sp.GetRequiredService<StaffDbContext>(), sp.GetRequiredService<TokenDbContext>(),
                sp.GetRequiredService<RoomsDbContext>(), .. sp.GetServices<DbContext>()];
            foreach (var db in contexts)
            {
                db.Database.SetDbConnection(connection, contextOwnsConnection: false);
                await db.Database.MigrateAsync();
            }
        }

        await using var seedScope = services.CreateAsyncScope();
        var seed = seedScope.ServiceProvider;
        await IdentityModule.RegisterClientAsync(seed.GetRequiredService<IOpenIddictApplicationManager>(), secret);
        await DevelopmentSeed.RunAsync(seed.GetRequiredService<StaffDbContext>(),
            seed.GetRequiredService<UserManager<Staff>>(), setup);
        if (setup.GetValue<bool>("Seed:RoomLayout"))
            await DevelopmentRoomSeed.RunAsync(setup.GetConnectionString("Rooms")!);
    }
}
