using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SecureManagement.Reservations.Domain;
using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Reservations.Persistence;

public sealed class ReservationsDbContext(DbContextOptions<ReservationsDbContext> options, ITenantContext tenant) : DbContext(options)
{
    private Guid Hotel => tenant.TenantId;

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("reservations");
        model.Entity<Allocation>(e =>
        {
            e.ToTable("allocation");
            e.Property(x => x.TenantId).HasColumnName("tenant_id");
            e.HasQueryFilter(x => x.TenantId == Hotel);
            e.HasAlternateKey(x => new { x.TenantId, x.Id });
        });
        model.Entity<Stay>(e =>
        {
            e.ToTable("stay");
            e.Property(x => x.TenantId).HasColumnName("tenant_id");
            e.HasQueryFilter(x => x.TenantId == Hotel);
            e.HasAlternateKey(x => new { x.TenantId, x.Id });
        });
        model.Entity<Stay>().HasIndex(x => new {x.TenantId,x.RoomId}).IsUnique().HasFilter("\"Ended\" IS NULL");
        model.Entity<Stay>().HasOne<Allocation>().WithMany().HasForeignKey(x => new {x.TenantId,x.AllocationId})
            .HasPrincipalKey(x => new {x.TenantId,x.Id});
        model.Entity<Allocation>().HasIndex(x => new {x.TenantId,x.RoomId,x.Status});
    }
}

internal sealed class ReservationsDesignFactory : IDesignTimeDbContextFactory<ReservationsDbContext>, ITenantContext
{
    public Guid TenantId => throw new InvalidOperationException();
    public Guid UserId => throw new InvalidOperationException();
    public ReservationsDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ReservationsDbContext>().UseNpgsql("Host=localhost;Database=hotel",
            pg => pg.MigrationsHistoryTable("__EFMigrationsHistory","reservations")).Options, this);
}
