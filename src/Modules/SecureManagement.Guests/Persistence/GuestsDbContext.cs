using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SecureManagement.Guests.Domain;
using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Guests.Persistence;

public sealed class GuestsDbContext(DbContextOptions<GuestsDbContext> options, ITenantContext tenant) : DbContext(options)
{
    private Guid Hotel => tenant.TenantId;

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("guests");
        model.Entity<Guest>(e =>
        {
            e.ToTable("guest");
            e.Property(x => x.TenantId).HasColumnName("tenant_id");
            e.HasQueryFilter(x => x.TenantId == Hotel);
            e.HasAlternateKey(x => new { x.TenantId, x.Id });
        });
        
    }
}

internal sealed class GuestsDesignFactory : IDesignTimeDbContextFactory<GuestsDbContext>, ITenantContext
{
    public Guid TenantId => throw new InvalidOperationException();
    public Guid UserId => throw new InvalidOperationException();
    public GuestsDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<GuestsDbContext>().UseNpgsql("Host=localhost;Database=hotel",
            pg => pg.MigrationsHistoryTable("__EFMigrationsHistory","guests")).Options, this);
}
