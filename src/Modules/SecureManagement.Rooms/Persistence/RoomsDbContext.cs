using Microsoft.EntityFrameworkCore;
using SecureManagement.Rooms.Domain;
using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Rooms.Persistence;

public sealed class RoomsDbContext(DbContextOptions<RoomsDbContext> options, ITenantContext tenant)
    : DbContext(options), ITenantStore
{
    public DbSet<Room> Rooms => Set<Room>();
    private Guid CurrentHotel => tenant.TenantId;

    public static void Configure(DbContextOptionsBuilder builder, string connection) =>
        builder.UseNpgsql(connection, pg => pg.MigrationsHistoryTable("__EFMigrationsHistory", "rooms"));

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("rooms");
        var rooms = model.Entity<Room>();
        rooms.ToTable("room");
        rooms.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();
        rooms.Property(r => r.TenantId).HasColumnName("tenant_id");
        rooms.Property(r => r.Number).HasColumnName("number").HasMaxLength(32);
        rooms.HasIndex(r => new { r.TenantId, r.Number }).IsUnique().HasDatabaseName("uq_room_number");
        rooms.HasQueryFilter(r => r.TenantId == CurrentHotel);
        rooms.HasAlternateKey(x => new { x.TenantId, x.Id });
        rooms.Property(x => x.Active).HasDefaultValue(true).HasSentinel(true);
        rooms.Property(x => x.Version).IsConcurrencyToken();
        void Map<T>(string name) where T : class, IHotelItem
        {
            var e = model.Entity<T>();
            e.ToTable(name);
            e.Property(x => x.TenantId).HasColumnName("tenant_id");
            e.HasAlternateKey(x => new { x.TenantId, x.Id });
            e.HasQueryFilter(x => x.TenantId == CurrentHotel);
        }
        Map<HotelSettings>("settings");
        Map<Building>("building");
        Map<Floor>("floor");
        Map<RoomType>("room_type");
        Map<Amenity>("amenity");
        Map<RoomLink>("room_link");
        Map<CommandReceipt>("receipt");
        Map<Transition>("transition");
        model.Entity<HotelSettings>().Property(x => x.Revision).IsConcurrencyToken();
        model.Entity<Floor>().HasOne<Building>().WithMany().HasForeignKey(x => new {x.TenantId,x.BuildingId})
            .HasPrincipalKey(x => new {x.TenantId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        rooms.HasOne<Floor>().WithMany().HasForeignKey(x => new {x.TenantId,x.FloorId})
            .HasPrincipalKey(x => new {x.TenantId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        rooms.HasOne<RoomType>().WithMany().HasForeignKey(x => new {x.TenantId,x.TypeId})
            .HasPrincipalKey(x => new {x.TenantId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        var link = model.Entity<RoomLink>();
        link.HasIndex(x => new { x.TenantId,x.First,x.Second }).IsUnique();
        link.ToTable(t => t.HasCheckConstraint("ordered_link", "\"First\" < \"Second\""));
        link.HasOne<Room>().WithMany().HasForeignKey(x => new { x.TenantId,x.First }).HasPrincipalKey(x => new { x.TenantId,x.Id });
        link.HasOne<Room>().WithMany().HasForeignKey(x => new { x.TenantId,x.Second }).HasPrincipalKey(x => new { x.TenantId,x.Id });
        model.Entity<CommandReceipt>().HasIndex(x => new { x.TenantId, x.Actor, x.RequestId }).IsUnique();

        var audit = model.Entity<AuditEntry>();
        audit.ToTable("audit");
        audit.Property(x => x.TenantId).HasColumnName("tenant_id");
        audit.HasQueryFilter(x => x.TenantId == CurrentHotel);
    }

    public void Audit(Guid actor, string action, Guid resource, string correlation) =>
        Add(new AuditEntry(Guid.NewGuid(), CurrentHotel, actor, action, resource, correlation, DateTimeOffset.UtcNow));

    private sealed record AuditEntry(Guid Id, Guid TenantId, Guid Actor, string Action,
        Guid Resource, string Correlation, DateTimeOffset OccurredAt);
}
