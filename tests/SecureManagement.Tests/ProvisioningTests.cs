using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SecureManagement.Infrastructure.Persistence;

public class ProvisioningTests
{
    [Fact]
    public void Initial_access_migration_has_its_own_history_and_provisions_both_schemas()
    {
        using var db = new ProvisioningDesignFactory().CreateDbContext([]);
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Contains(db.Database.GetMigrations(), id => id.EndsWith("_InitialDatabaseAccess"));
        var script = db.GetService<IMigrator>().GenerateScript();
        Assert.Contains("__ProvisioningMigrations", script);
        Assert.Contains("ALTER SCHEMA auth OWNER TO sm_migrate", script);
        Assert.Contains("ALTER SCHEMA rooms OWNER TO sm_migrate", script);
        Assert.Contains("GRANT USAGE ON SCHEMA rooms TO sm_hotel", script);
        Assert.Contains("GRANT USAGE ON SCHEMA auth TO sm_identity", script);
        Assert.Contains("current_database() = 'hotel_test'", script);
        Assert.DoesNotContain("DROP ROLE", script);
    }

    [Theory]
    [InlineData("127.0.0.1", "postgres")]
    [InlineData("127.0.0.1", "production")]
    [InlineData("remote.invalid", "hotel")]
    public async Task Rejects_other_databases_before_connecting(string host, string name)
    {
        using var config = new Microsoft.Extensions.Configuration.ConfigurationManager
        {
            ["ConnectionStrings:Provisioning"] = $"Host={host};Database={name};Username=postgres;Password=unused"
        };
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => ProvisioningDbContext.ApplyAsync(config));
        Assert.Contains("hotel_test", error.Message);
    }
}
