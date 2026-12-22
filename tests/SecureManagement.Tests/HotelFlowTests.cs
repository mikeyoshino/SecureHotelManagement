using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Guests.Persistence;
using SecureManagement.Housekeeping.Domain;
using SecureManagement.Housekeeping.Persistence;
using SecureManagement.Identity;
using SecureManagement.Identity.Persistence;
using SecureManagement.Maintenance.Persistence;
using SecureManagement.Reservations.Domain;
using SecureManagement.Reservations.Persistence;
using SecureManagement.Rooms.Domain;
using SecureManagement.Rooms.Persistence;
using SecureManagement.SharedKernel.Tenancy;

public sealed class HotelFlowTests : ITenantContext
{
    public Guid TenantId { get; } = Guid.NewGuid();
    public Guid UserId { get; } = Guid.NewGuid();
    private static DbContextOptions<T> Options<T>() where T : DbContext =>
        new DbContextOptionsBuilder<T>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
    private sealed class LockClock : TimeProvider
    {
        public DateTimeOffset Value { get; set; } = DateTimeOffset.UtcNow;
        public TimeSpan Step { get; set; }
        public override DateTimeOffset GetUtcNow()
        {
            var result = Value;
            Value += Step;
            return result;
        }
    }
    private readonly LockClock clock = new();
    private readonly HotelData data;
    private readonly RoomWriter writer;
    private readonly RoomOperations work;
    private readonly FrontDesk desk;
    private readonly BoardReader reader;
    private readonly StaffDbContext staff = new(Options<StaffDbContext>());
    private readonly Room[] rooms;

    public HotelFlowTests()
    {
        var db = new RoomsDbContext(Options<RoomsDbContext>(), this);
        var hk = new HousekeepingDbContext(Options<HousekeepingDbContext>(), this);
        staff.Add(new Hotel(TenantId, "Hotel"));
        staff.Add(new Staff { Id = UserId, UserName = "Manager" });
        staff.Add(new Membership { TenantId = TenantId, UserId = UserId, Active = true, Role = HotelRole.Manager });
        staff.SaveChanges();
        data = new(db, hk, new(Options<MaintenanceDbContext>(), this), new(Options<ReservationsDbContext>(), this),
            new(Options<GuestsDbContext>(), this), this, new(new MembershipReader(staff), this, hk), new(staff), clock);
        writer = new(data, new HttpContextAccessor());
        work = new(data, writer);
        desk = new(data, writer, work);
        reader = new(data, work);
        var b = new Building { TenantId = TenantId };
        var floor = new Floor { TenantId = TenantId, BuildingId = b.Id };
        var type = new RoomType { TenantId = TenantId, Rate = 1800m, Adults = 2 };
        db.AddRange(b, floor, type);
        rooms = [Room.Create(TenantId, "001A"), Room.Create(TenantId, "001B")];
        foreach (var room in rooms)
        {
            room.Configure(new() { Number = room.Number, TypeId = type.Id, FloorId = floor.Id });
            db.Add(room);
            hk.Add(new CleaningJob { TenantId = TenantId, RoomId = room.Id, Closed = true, State = "Clean", Created = DateTimeOffset.UtcNow });
        }
        db.SaveChanges(); hk.SaveChanges();
    }
    private static WriteStamp Stamp(params Room[] rooms) => new(Guid.NewGuid(), rooms.Select(r => new RoomVersion(r.Id, r.Version)).ToArray());
    private BookingInput Quote(int count = 1)
    {
        var a = new BookingInput { Arrival = data.Today, Departure = data.Today.AddDays(2), Name = "Test Guest", Phone = "555", Quantity = count };
        var quote = desk.Quote(rooms[0].Id, a);
        Assert.Equal(3600m * count, quote.Total);
        a.Selected = quote.Rooms;
        return a;
    }
    [Fact]
    public async Task Expiry_during_lock_wait_rejects_confirmation()
    {
        await data.LoadAsync(default);
        var a = Quote();
        await desk.HoldRooms(new(rooms[0].Id, Stamp(rooms[0]), a));
        await data.Guests.SaveChangesAsync(); await data.Bookings.SaveChangesAsync();
        a.Id = data.Allocations.Single().Id;
        clock.Value = clock.Value.AddMinutes(29);
        clock.Step = TimeSpan.FromMinutes(1);
        var request = new ConfirmRoomsRequest(rooms[0].Id, Stamp(rooms[0]), a);
        await Assert.ThrowsAsync<OperationFailure>(() => writer.ExecuteAsync(request, StaffPermissions.Guests,
            () => desk.ConfirmRooms(request), default));
    }

    [Fact]
    public async Task Past_window_does_not_mask_next_vip()
    {
        await data.LoadAsync(default);
        var room = rooms[0];
        data.Policy.Mode = "Selective"; data.Policy.Vip = true;
        data.Allocations.Add(new Allocation { TenantId = TenantId, RoomId = room.Id, Arrival = data.Today.AddDays(-2), Departure = data.Today, Waiting = true });
        var a = Quote(); a.Vip = true;
        await desk.ConfirmRooms(new(room.Id, Stamp(room), a));
        Assert.Equal("PendingInspection", data.Jobs[room.Id].State);
        Assert.True(data.Allocations[0].Waiting);
    }

    [Fact]
    public async Task Vip_move_to_occupied_departing_room_cannot_open_review()
    {
        await data.LoadAsync(default);
        var booking = Quote();
        booking.Vip = true;
        var source = rooms[0]; var dest = rooms[1];
        await desk.ConfirmRooms(new(source.Id, Stamp(source), booking));
        var actual = Assert.Single(data.Allocations);
        var input = new StayInput { Id = actual.Id, Verified = true, Terms = true, Destination = dest.Id, Reason = "change" };
        await desk.CheckIn(new(source.Id, Stamp(source), input));
        data.Policy.Mode = "Selective"; data.Policy.Vip = true;
        data.Stays[dest.Id] = new Stay { TenantId = TenantId, RoomId = dest.Id, Departure = data.Today, Late = TimeOnly.MaxValue };
        await Assert.ThrowsAsync<OperationFailure>(async () => await desk.MoveGuest(new(source.Id, Stamp(rooms), input)));
        Assert.Equal("Clean", data.Jobs[dest.Id].State);
        Assert.Equal(source.Id, actual.RoomId);
    }

    [Fact]
    public async Task Held_group_includes_the_other_rooms_warning()
    {
        await data.LoadAsync(default);
        await work.CloseRoom(new(rooms[1].Id, Stamp(rooms[1]), new() { Mode = "OOS", Estimate = data.Today, Issue = "TV", Reason = "TV" }));
        var a = Quote(2); a.Acknowledge = true;
        await desk.HoldRooms(new(rooms[0].Id, Stamp(rooms), a));
        await data.Guests.SaveChangesAsync(); await data.Bookings.SaveChangesAsync(); await data.Repairs.SaveChangesAsync();
        var drawer = await reader.DrawerAsync(rooms[0].Id, default);
        var held = Assert.Single(drawer.Reservations!);
        Assert.Contains(held.Booking.Selected, r => r.Id == rooms[1].Id && r.Warning);
    }

    [Fact]
    public async Task Revision_poll_matches_board_without_tracking_guest_or_job_history()
    {
        await data.LoadAsync(default);
        await desk.ConfirmRooms(new(rooms[0].Id, Stamp(rooms[0]), Quote()));
        await data.Guests.SaveChangesAsync();
        await data.Bookings.SaveChangesAsync();
        var board = await reader.BoardAsync(new(), default);
        data.Inventory.ChangeTracker.Clear(); data.Bookings.ChangeTracker.Clear();
        data.Cleaning.ChangeTracker.Clear(); data.Guests.ChangeTracker.Clear();
        Assert.Equal(board.Revision, (await reader.RevisionAsync(default)).Revision);
        Assert.Empty(data.Guests.ChangeTracker.Entries());
        Assert.Empty(data.Bookings.ChangeTracker.Entries());
        Assert.Empty(data.Cleaning.ChangeTracker.Entries());
        Assert.Empty(data.Inventory.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Hold_arrive_move_replay_then_checkout()
    {
        var first = rooms[0]; var second = rooms[1];
        await data.LoadAsync(default);
        var a = Quote();
        await desk.HoldRooms(new(first.Id, Stamp(first), a));
        var allocation = Assert.Single(data.Allocations);
        a.Id = allocation.Id;
        await desk.ConfirmRooms(new(first.Id, Stamp(first), a));
        var input = new StayInput { Id = a.Id, Verified = true, Terms = true, Destination = second.Id, Reason = "request", Dnd = true };
        await desk.CheckIn(new(first.Id, Stamp(first), input));
        await desk.SetDnd(new(first.Id, Stamp(first), input));
        await data.Guests.SaveChangesAsync(); await data.Bookings.SaveChangesAsync();
        var move = new MoveGuestRequest(first.Id, Stamp(first, second), input);
        Task<MutationResult> Move() => writer.ExecuteAsync(move, StaffPermissions.Guests, () => desk.MoveGuest(move), default);
        var result = await Move();
        await data.Inventory.SaveChangesAsync(); await data.Cleaning.SaveChangesAsync(); await data.Bookings.SaveChangesAsync();
        Assert.Equal(result.ResourceId, (await Move()).ResourceId);
        Assert.Single(data.Stays); Assert.False(data.Dnd(first.Id));
        Assert.Single(data.Cleaning.Set<CleaningJob>().Where(j => !j.Closed));
        Assert.Single(data.Inventory.Set<CommandReceipt>());
        var checkout = new CheckOutRequest(second.Id, Stamp(second), input);
        Assert.Throws<OperationFailure>(() => { desk.CheckOut(checkout).GetAwaiter().GetResult(); });
        input.Balance = input.Deposit = input.Keys = input.Minibar = true; input.Settlement = "T-100";
        await desk.CheckOut(checkout);
        Assert.Empty(data.Stays);
        Assert.Equal("Dirty", data.Jobs[second.Id].State);
    }
    [Fact]
    public async Task Directly_cleaned_next_vip_needs_review_and_viewer_receives_no_guest_fields()
    {
        await data.LoadAsync(default);
        data.Policy.Mode = "Selective"; data.Policy.Vip = true;
        var a = Quote(2); a.Vip = true;
        await desk.ConfirmRooms(new(rooms[0].Id, Stamp(rooms), a));
        Assert.All(data.Jobs.Values, j => Assert.Equal("PendingInspection", j.State));
        await data.Guests.SaveChangesAsync(); await data.Cleaning.SaveChangesAsync(); await data.Bookings.SaveChangesAsync();
        var m = await staff.Memberships.SingleAsync();
        m.Role = HotelRole.Viewer; await staff.SaveChangesAsync();
        var json = System.Text.Json.JsonSerializer.Serialize(await reader.DrawerAsync(rooms[0].Id, default));
        Assert.DoesNotContain("Guest", json); Assert.DoesNotContain("Reservations", json);
        m.Role = HotelRole.Housekeeper; await staff.SaveChangesAsync();
        var page = await reader.BoardAsync(new(), default);
        Assert.Equal(0, page.Counts.All);
        Assert.Equal(404, (await Assert.ThrowsAsync<OperationFailure>(() => reader.DrawerAsync(rooms[0].Id, default))).Status);
    }
    [Fact]
    public async Task Selective_review_job_without_submitter_can_be_returned_for_rework()
    {
        await data.LoadAsync(default);
        data.Policy.Mode = "Selective"; data.Policy.Vip = true;
        var a = Quote(); a.Vip = true;
        await desk.ConfirmRooms(new(rooms[0].Id, Stamp(rooms[0]), a));
        Assert.True(data.Jobs[rooms[0].Id].CanInspect(UserId));
    }
    [Fact]
    public async Task Oos_checkout_consumes_repair_flag_and_honors_dnd()
    {
        await data.LoadAsync(default);
        var first = rooms[0]; var id = first.Id; var stamp = Stamp(first);
        var repair = new RepairInput { Mode = "OOS", Issue = "Television", Reason = "Television", Estimate = data.Today };
        await work.CloseRoom(new(id, stamp, repair));
        await data.Repairs.SaveChangesAsync();
        var a = Quote(); a.Acknowledge = true;
        await desk.ConfirmRooms(new(id, stamp, a));
        var stay = new StayInput { Id = data.Allocations.Single().Id, Verified = true, Terms = true, Dnd = true };
        await Assert.ThrowsAsync<OperationFailure>(async () => await desk.CheckIn(new(id, stamp, stay)));
        stay.Acknowledge = true;
        await desk.CheckIn(new(id, stamp, stay)); await desk.SetDnd(new(id, stamp, stay));
        repair.TicketId = data.Closures[id].TicketId; repair.Confirm = true;
        await work.CompleteRepair(new(id, stamp, repair)); await work.ReturnRoom(new(id, stamp, repair));
        await data.Bookings.SaveChangesAsync(); await data.Repairs.SaveChangesAsync(); await data.LoadAsync(default);
        Assert.True(data.Dnd(id));
        stay.Balance = stay.Deposit = stay.Minibar = stay.Keys = true; stay.Settlement = "T-123";
        await desk.CheckOut(new(id, stamp, stay));
        Assert.True(data.Jobs[id].PostMaintenance);
        Assert.False(data.Deferred.Single().Deferred);
    }
}
