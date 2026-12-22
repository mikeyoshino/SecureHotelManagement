using Microsoft.EntityFrameworkCore;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Rooms.Domain;
using SecureManagement.Rooms.Persistence;
using SecureManagement.Identity;
using SecureManagement.Housekeeping.Domain;
using SecureManagement.Housekeeping.Persistence;
using SecureManagement.Maintenance.Domain;
using SecureManagement.Maintenance.Persistence;
using SecureManagement.Guests.Persistence;
using SecureManagement.Reservations.Domain;
using SecureManagement.Reservations.Persistence;
using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Api.Features.Rooms;

// Request-scoped, tracked operational snapshot. Sensitive guest records are fetched separately.
public sealed class HotelData(RoomsDbContext inventory, HousekeepingDbContext cleaning, MaintenanceDbContext repairs,
    ReservationsDbContext bookings, GuestsDbContext guests, ITenantContext tenant, RoomScope scope,
    StaffDirectory directory, TimeProvider clock)
{
    public RoomsDbContext Inventory => inventory;
    public HousekeepingDbContext Cleaning => cleaning;
    public MaintenanceDbContext Repairs => repairs;
    public ReservationsDbContext Bookings => bookings;
    public GuestsDbContext Guests => guests;
    public Guid Hotel => tenant.TenantId;
    public Guid Actor => tenant.UserId;
    public DateTimeOffset Now { get; private set; }
    public void RefreshTime() => Now = clock.GetUtcNow();
    public bool VipPreparation(Guid roomId) =>
        Active(roomId).FirstOrDefault(x => x.Status == "InHouse")?.Vip ??
        Active(roomId).FirstOrDefault(x => x.Status == "Confirmed" && x.Departure > Today)?.Vip ?? false;
    public DateTime Local => TimeZoneInfo.ConvertTime(Now, TimeZoneInfo.FindSystemTimeZoneById(Settings.Zone)).DateTime;
    public DateOnly Today => DateOnly.FromDateTime(Local);
    public HotelSettings Settings { get; private set; } = null!;
    public InspectionPolicy Policy { get; private set; } = null!;
    public IReadOnlySet<string> Permissions { get; private set; } = null!;
    public bool Has(string permission) => Permissions.Contains(permission);
    public string HotelName { get; private set; } = "";
    public string StaffName { get; private set; } = "";
    public StaffChoice[] Workers { get; private set; } = [];
    public Dictionary<Guid, Room> Rooms { get; private set; } = [];
    public Dictionary<Guid, Floor> Floors { get; private set; } = [];
    public Dictionary<Guid, Building> Buildings { get; private set; } = [];
    public Dictionary<Guid, RoomType> Types { get; private set; } = [];
    public Dictionary<Guid, Amenity> Amenities { get; private set; } = [];
    public Dictionary<Guid, CleaningJob> Jobs { get; private set; } = [];
    public Dictionary<Guid, Closure> Closures { get; private set; } = [];
    public List<Closure> Deferred { get; private set; } = [];
    public Dictionary<Guid, Stay> Stays { get; private set; } = [];
    public List<Allocation> Allocations { get; private set; } = [];
    public IEnumerable<Allocation> Active(Guid room) => Allocations.Where(x => x.RoomId == room && x.Active(Now))
        .OrderBy(x => x.Arrival).ThenBy(x => x.Id);
    public Room Room(Guid id) => Rooms.GetValueOrDefault(id) ?? throw OperationFailure.Missing();
    public Capacity Capacity(Room room) => room.TypeId is Guid type ? room.Effective(Types[type]) : new(0, 0, 0, []);
    public string Mode(Guid id) => Closures.GetValueOrDefault(id)?.Mode ?? "InService";
    public bool Dnd(Guid id) => Stays.GetValueOrDefault(id)?.Dnd == true;
    public bool Ready(Room room) => room.Active && room.Configured && !Stays.ContainsKey(room.Id) &&
        Mode(room.Id) == "InService" && Jobs.GetValueOrDefault(room.Id)?.State == "Clean";

    // Polling only needs visibility, versions and clock boundaries. Avoid loading task history,
    // room notes, guest requests or the setup catalog for each connected browser.
    public async Task<string> RevisionAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var permissions = await scope.GrantsAsync(ct);
        var assigned = await scope.AssignedOnlyAsync(permissions, ct);
        var settings = await inventory.Set<HotelSettings>().AsNoTracking().SingleOrDefaultAsync(ct) ?? new HotelSettings();
        var local = TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(settings.Zone)).DateTime;
        var visible = inventory.Rooms.AsNoTracking();
        if (assigned != null) visible = visible.Where(x => assigned.Contains(x.Id));
        var versions = await visible.Select(x => new { x.Id, x.Version }).ToArrayAsync(ct);
        var stays = bookings.Set<Stay>().Where(x => x.Ended == null);
        if (assigned != null) stays = stays.Where(x => assigned.Contains(x.RoomId));
        var deadlines = await stays.Select(x => new { x.RoomId, x.Departure, x.Late }).ToArrayAsync(ct);
        var overdue = deadlines.ToDictionary(x => x.RoomId, x => local >= x.Departure.ToDateTime(x.Late ?? settings.Checkout));
        var expiryIds = permissions.Contains(StaffPermissions.Guests)
            ? await bookings.Set<Allocation>().Where(x => x.Status == "Held" && x.Expires > now).Select(x => x.Id).ToArrayAsync(ct)
            : Array.Empty<Guid>();
        var workers = permissions.Contains(StaffPermissions.Assign) ? await directory.WorkersAsync(Hotel, ct) : [];
        return BoardReader.Digest(DateOnly.FromDateTime(local), permissions,
            versions.Select(x => new RevisionRoom(x.Id, x.Version, overdue.GetValueOrDefault(x.Id))),
            expiryIds, workers, permissions.Contains(StaffPermissions.Setup) ? settings.Revision : 0);
    }

    public async Task LoadAsync(CancellationToken ct, bool withBookings = true)
    {
        Now = clock.GetUtcNow();
        Permissions = await scope.GrantsAsync(ct);
        var assigned = await scope.AssignedOnlyAsync(Permissions, ct);
        var query = inventory.Rooms.AsQueryable();
        if (assigned != null) query = query.Where(r => assigned.Contains(r.Id));
        Rooms = await query.ToDictionaryAsync(x => x.Id, ct);
        var ids = Rooms.Keys.ToArray();
        Settings = await inventory.Set<HotelSettings>().SingleOrDefaultAsync(ct) ?? new() { Id = Hotel, TenantId = Hotel };
        Policy = await cleaning.Set<InspectionPolicy>().SingleOrDefaultAsync(ct) ?? new() { TenantId = Hotel };
        Buildings = await inventory.Set<Building>().ToDictionaryAsync(x => x.Id, ct);
        Floors = await inventory.Set<Floor>().ToDictionaryAsync(x => x.Id, ct);
        Types = await inventory.Set<RoomType>().ToDictionaryAsync(x => x.Id, ct);
        Amenities = await inventory.Set<Amenity>().ToDictionaryAsync(x => x.Id, ct);
        Jobs = await cleaning.Set<CleaningJob>().Where(j => ids.Contains(j.RoomId))
            .GroupBy(j => j.RoomId).Select(g => g.OrderBy(j => j.Closed).ThenByDescending(j => j.Created).ThenByDescending(j => j.Id).First())
            .ToDictionaryAsync(j => j.RoomId, ct);
        var closures = await repairs.Set<Closure>().Where(c => ids.Contains(c.RoomId) && (!c.Returned || c.Deferred)).ToListAsync(ct);
        Closures = closures.Where(c => !c.Returned).ToDictionary(c => c.RoomId);
        Deferred = closures.Where(c => c.Deferred).ToList();
        Stays = await bookings.Set<Stay>().Where(s => ids.Contains(s.RoomId) && s.Ended == null).ToDictionaryAsync(s => s.RoomId, ct);
        if (withBookings)
            Allocations = await bookings.Set<Allocation>().Where(a => ids.Contains(a.RoomId) &&
                (a.Status == "Confirmed" || a.Status == "Held" || a.Status == "InHouse")).ToListAsync(ct);
        Workers = await directory.WorkersAsync(Hotel, ct);
        (HotelName, StaffName) = await directory.ProfileAsync(Hotel, Actor, ct);
    }
}
