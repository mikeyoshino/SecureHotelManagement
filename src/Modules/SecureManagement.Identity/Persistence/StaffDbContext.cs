using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SecureManagement.Identity.Persistence;

public sealed class Staff : IdentityUser<Guid>;
public sealed record Hotel(Guid Id, string Name);

public sealed class Membership
{
    public Guid UserId { get; init; }
    public Guid TenantId { get; init; }
    public bool Active { get; set; }
    public Contracts.Rooms.HotelRole Role { get; set; }
}

public sealed class StaffDbContext(DbContextOptions<StaffDbContext> options)
    : IdentityDbContext<Staff, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Hotel> Hotels => Set<Hotel>();
    public DbSet<Membership> Memberships => Set<Membership>();

    public static void Configure(DbContextOptionsBuilder builder, string connection) =>
        builder.UseNpgsql(connection, pg => pg.MigrationsHistoryTable("__StaffMigrations", "auth"));

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.HasDefaultSchema("auth");
        var membership = model.Entity<Membership>();
        membership.HasKey(x => new { x.UserId, x.TenantId });
        membership.HasOne<Staff>().WithMany().HasForeignKey(x => x.UserId);
        membership.HasOne<Hotel>().WithMany().HasForeignKey(x => x.TenantId);
    }
}

internal sealed class StaffDesignFactory : IDesignTimeDbContextFactory<StaffDbContext>
{
    public StaffDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<StaffDbContext>();
        StaffDbContext.Configure(builder, "Host=localhost;Database=hotel");
        return new StaffDbContext(builder.Options);
    }
}
