using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SecureManagement.Housekeeping.Domain;
using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Housekeeping.Persistence;

public sealed class HousekeepingDbContext(DbContextOptions<HousekeepingDbContext> options, ITenantContext tenant) : DbContext(options)
{
    private Guid Hotel => tenant.TenantId;

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("housekeeping");
        model.Entity<InspectionPolicy>(e =>
        {
            e.ToTable("inspectionpolicy");
            e.Property(x => x.TenantId).HasColumnName("tenant_id");
            e.HasQueryFilter(x => x.TenantId == Hotel);
            e.HasAlternateKey(x => new { x.TenantId, x.Id });
        });
        model.Entity<CleaningJob>(e =>
        {
            e.ToTable("cleaningjob");
            e.Property(x => x.TenantId).HasColumnName("tenant_id");
            e.HasQueryFilter(x => x.TenantId == Hotel);
            e.HasAlternateKey(x => new { x.TenantId, x.Id });
        });
        model.Entity<InspectionPolicy>().HasIndex(x => x.TenantId).IsUnique();
        model.Entity<InspectionPolicy>().Property(x => x.Revision).IsConcurrencyToken();
        model.Entity<CleaningJob>().HasIndex(x => new {x.TenantId,x.RoomId}).IsUnique().HasFilter("NOT \"Closed\"");
    }
}

internal sealed class HousekeepingDesignFactory : IDesignTimeDbContextFactory<HousekeepingDbContext>, ITenantContext
{
    public Guid TenantId => throw new InvalidOperationException();
    public Guid UserId => throw new InvalidOperationException();
    public HousekeepingDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<HousekeepingDbContext>().UseNpgsql("Host=localhost;Database=hotel",
            pg => pg.MigrationsHistoryTable("__EFMigrationsHistory","housekeeping")).Options, this);
}
