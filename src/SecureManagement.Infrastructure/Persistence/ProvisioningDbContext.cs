using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace SecureManagement.Infrastructure.Persistence;

// Only used by the development initializer, never registered in the running API.
public sealed class ProvisioningDbContext(DbContextOptions<ProvisioningDbContext> options) : DbContext(options)
{
    internal static ProvisioningDbContext Create(string connection) =>
        new(new DbContextOptionsBuilder<ProvisioningDbContext>()
            .UseNpgsql(connection, pg => pg.MigrationsHistoryTable("__ProvisioningMigrations", "public"))
            .Options);

    public static async Task ApplyAsync(IConfiguration config)
    {
        var admin = new NpgsqlConnectionStringBuilder(config.GetConnectionString("Provisioning")
            ?? throw new InvalidOperationException("Missing development provisioning connection."))
        {
            Pooling = false
        };
        if (admin.Host != "127.0.0.1" || admin.Database is not ("hotel" or "hotel_test"))
            throw new InvalidOperationException("Local provisioning only supports hotel and hotel_test on loopback.");

        string Password(string role)
        {
            var connection = new NpgsqlConnectionStringBuilder(config.GetConnectionString(role));
            if (connection.Database != admin.Database || connection.Host != admin.Host ||
                connection.Port != admin.Port || string.IsNullOrWhiteSpace(connection.Password))
                throw new InvalidOperationException($"Invalid local {role} connection.");
            return connection.Password;
        }

        var migration = Password("Migration");
        var identity = Password("Identity");
        var hotel = Password("Rooms");
        var observer = admin.Database == "hotel_test" ? Password("AuditTest") : "";

        await using var db = Create(admin.ConnectionString);
        var creator = db.GetService<IRelationalDatabaseCreator>();
        if (!await creator.ExistsAsync()) await creator.CreateAsync();

        // Keep parameters off the migration history and out of generated migration files.
        // This non-pooled connection lives only for the provisioning migration.
        await db.Database.OpenConnectionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            SELECT set_config('provision.sm_migrate', {migration}, false),
                   set_config('provision.sm_identity', {identity}, false),
                   set_config('provision.sm_hotel', {hotel}, false),
                   set_config('provision.sm_observer', {observer}, false)
            """);
        await db.Database.MigrateAsync();
    }
}

public sealed class ProvisioningDesignFactory : IDesignTimeDbContextFactory<ProvisioningDbContext>
{
    public ProvisioningDbContext CreateDbContext(string[] args) =>
        ProvisioningDbContext.Create("Host=127.0.0.1;Port=55432;Database=hotel");
}
