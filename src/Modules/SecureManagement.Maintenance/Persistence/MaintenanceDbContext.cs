using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SecureManagement.Maintenance.Domain;
using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Maintenance.Persistence;

public sealed class MaintenanceDbContext(DbContextOptions<MaintenanceDbContext> options, ITenantContext tenant) : DbContext(options)
{
    private Guid Hotel => tenant.TenantId;

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("maintenance");
        model.Entity<RepairTicket>(e =>
        {
            e.ToTable("repairticket");
            e.Property(x => x.TenantId).HasColumnName("tenant_id");
            e.HasQueryFilter(x => x.TenantId == Hotel);
            e.HasAlternateKey(x => new { x.TenantId, x.Id });
        });
        model.Entity<Closure>(e =>
        {
            e.ToTable("closure");
            e.Property(x => x.TenantId).HasColumnName("tenant_id");
            e.HasQueryFilter(x => x.TenantId == Hotel);
            e.HasAlternateKey(x => new { x.TenantId, x.Id });
        });
        model.Entity<Closure>().HasIndex(x => new {x.TenantId,x.RoomId}).IsUnique().HasFilter("NOT \"Returned\"");
        model.Entity<Closure>().HasOne<RepairTicket>().WithMany().HasForeignKey(x => new {x.TenantId,x.TicketId})
            .HasPrincipalKey(x => new {x.TenantId,x.Id});
    }
}

internal sealed class MaintenanceDesignFactory : IDesignTimeDbContextFactory<MaintenanceDbContext>, ITenantContext
{
    public Guid TenantId => throw new InvalidOperationException();
    public Guid UserId => throw new InvalidOperationException();
    public MaintenanceDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<MaintenanceDbContext>().UseNpgsql("Host=localhost;Database=hotel",
            pg => pg.MigrationsHistoryTable("__EFMigrationsHistory","maintenance")).Options, this);
}
