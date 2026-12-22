using Microsoft.EntityFrameworkCore;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Guests.Domain;
using SecureManagement.Reservations.Domain;
using SecureManagement.Rooms.Domain;
using SecureManagement.SharedKernel.Tenancy;
using static SecureManagement.SharedKernel.Tenancy.OperationFailure;

namespace SecureManagement.Api.Features.Rooms;

public sealed partial class FrontDesk(HotelData d, RoomWriter writer, RoomOperations operations)
{
    public static void Validate(BookingInput a, DateOnly today)
    {
        Require(a.Arrival >= today && a.Departure.DayNumber - a.Arrival.DayNumber is >= 1 and <= 60 &&
            a.Quantity is >= 1 and <= 10 && a.Adults > 0 && a.Children >= 0, "ตรวจสอบวันที่ จำนวนห้อง และจำนวนผู้เข้าพัก", 400);
    }
    private static void Contact(BookingInput a)
    {
        Require(!string.IsNullOrWhiteSpace(a.Name) && !string.IsNullOrWhiteSpace(a.Phone) && !string.IsNullOrWhiteSpace(a.Source)
            && a.Name.Length <= 150 && a.Phone.Length <= 40 && a.Source.Length <= 80 && a.Requests is { Length: <= 1000 }, "ระบุผู้เข้าพัก โทรศัพท์ และช่องทาง", 400);
    }
    private bool Available(Room r, DateOnly from, DateOnly to, int adults, int children, Guid? except = null)
    {
        var c = d.Capacity(r);
        return r.Active && r.Configured && d.Mode(r.Id) != "OOO" && adults <= c.Adults && children <= c.Children &&
            !d.Active(r.Id).Any(x => x.Id != except && x.Overlaps(from, to)) &&
            !(d.Stays.TryGetValue(r.Id, out var s) && s.AllocationId != except && s.Blocks(from, d.Local, d.Settings.Checkout));
    }
    public QuoteResponse Quote(Guid id, BookingInput a)
    {
        var first = d.Room(id);
        if (a.Arrival == default)
        {
            var date = Enumerable.Range(0, 365).Select(i => d.Today.AddDays(i)).FirstOrDefault(day =>
                Available(first, day, day.AddDays(1), a.Adults, a.Children));
            Require(date != default, "ไม่มีห้องว่างภายใน 365 วัน");
            a = a with { Arrival = date, Departure = date.AddDays(1) };
        }
        Validate(a, d.Today);
        var selected = d.Rooms.Values.Where(r => r.TypeId == first.TypeId && Available(r, a.Arrival, a.Departure, a.Adults, a.Children))
            .OrderByDescending(r => r.Id == id).ThenBy(r => r.Number, StringComparer.Ordinal).Take(a.Quantity)
            .Select(r => new QuotedRoom(r.Id, r.Version, r.Number, d.Capacity(r).Rate, d.Mode(r.Id) == "OOS")).ToArray();
        Require(selected.Length == a.Quantity && selected[0].Id == id, "ห้องว่างไม่เพียงพอหรือเกินความจุ");
        return new(a.Arrival, a.Departure, selected, selected.Sum(x => x.Rate) * (a.Departure.DayNumber - a.Arrival.DayNumber), d.Settings.Currency);
    }
    private void Expire(Guid room)
    {
        foreach (var prior in d.Allocations.Where(x => x.RoomId == room && x.Status == "Held" && x.Expires <= d.Now))
            prior.Status = "Expired";
    }
    private void AcceptWarning(Guid room, bool accepted) =>
        Require(d.Mode(room) != "OOS" || accepted, "กรุณายอมรับคำเตือน OOS");
    private Guid Reserve(Guid id, BookingInput a, bool held)
    {
        Contact(a); Validate(a, d.Today);
        var quote = Quote(id, a);
        Require(a.Selected != null && quote.Rooms.SequenceEqual(a.Selected), "ราคาและห้องเปลี่ยนแล้ว กรุณาตรวจสอบอีกครั้ง");
        var guest = new Guest { TenantId = d.Hotel, Name = a.Name.Trim(), Phone = a.Phone.Trim() };
        d.Guests.Add(guest);
        var group = Guid.NewGuid();
        foreach (var r in quote.Rooms)
        {
            AcceptWarning(r.Id, a.Acknowledge);
            Expire(r.Id);
            var item = new Allocation
            {
                TenantId = d.Hotel,
                RoomId = r.Id,
                GroupId = group,
                GuestId = guest.Id,
                Arrival = a.Arrival,
                Departure = a.Departure,
                Adults = a.Adults,
                Children = a.Children,
                Rate = r.Rate,
                Source = a.Source,
                Requests = a.Requests,
                Vip = a.Vip,
                Acknowledged = a.Acknowledge,
                Status = held ? "Held" : "Confirmed",
                Expires = held ? d.Now.AddMinutes(30) : null
            };
            d.Bookings.Add(item); d.Allocations.Add(item);
            writer.Touch(r.Id);
            if (!held) operations.Reconcile(r.Id);
        }
        return group;
    }
    private Allocation Find(Guid room, Guid id) => d.Active(room).SingleOrDefault(x => x.Id == id) ?? throw Missing();
    public Task<Guid> HoldRooms(HoldRoomsRequest q) => Task.FromResult(Reserve(q.RoomId, q.Data, true));
    public Task<Guid> ConfirmRooms(ConfirmRoomsRequest q) => Task.FromResult(q.Data.Id == default ?
        Reserve(q.RoomId, q.Data, false) : Held(q.RoomId, q.Data, true));
    public Task<Guid> ReleaseHold(ReleaseHoldRequest q) => Task.FromResult(Held(q.RoomId, q.Data, false));
    private Guid Held(Guid room, BookingInput a, bool confirm)
    {
        var item = d.Allocations.SingleOrDefault(x => x.RoomId == room && x.Id == a.Id) ?? throw Missing();
        Require(item.Status == "Held" && item.Active(d.Now), "หมดเวลาพักการจอง");
        foreach (var x in d.Allocations.Where(x => x.GroupId == item.GroupId && x.Status == "Held"))
        {
            if (confirm)
            {
                Require(x.Active(d.Now) && x.Arrival >= d.Today && Available(d.Room(x.RoomId), x.Arrival, x.Departure, x.Adults, x.Children, x.Id), "ไม่สามารถยืนยันได้");
                AcceptWarning(x.RoomId, a.Acknowledge); x.Acknowledged = a.Acknowledge;
            }
            x.Status = confirm ? "Confirmed" : "Released";
            writer.Touch(x.RoomId);
            operations.Reconcile(x.RoomId);
        }
        return item.GroupId;
    }
    public async Task<Guid> EditReservation(EditReservationRequest q)
    {
        var a = q.Data;
        var x = Find(q.RoomId, a.Id);
        Require(x.Status is "Confirmed" or "Held", "แก้ไขไม่ได้");
        Validate(a, d.Today); Contact(a);
        Require(a.Quantity == 1 && Available(d.Room(q.RoomId), a.Arrival, a.Departure, a.Adults, a.Children, x.Id), "ห้องไม่ว่าง");
        AcceptWarning(q.RoomId, a.Acknowledge);
        Expire(q.RoomId);
        // A single allocation edit must not mutate other rooms in its original group.
        var guest = await d.Guests.Set<Guest>().SingleAsync(g => g.Id == x.GuestId);
        if (guest.Name != a.Name || guest.Phone != a.Phone)
        {
            var edited = new Guest { TenantId = d.Hotel, Name = a.Name.Trim(), Phone = a.Phone.Trim() };
            d.Guests.Add(edited); x.GuestId = edited.Id;
        }
        x.Arrival = a.Arrival; x.Departure = a.Departure; x.Adults = a.Adults; x.Children = a.Children;
        x.Vip = a.Vip; x.Source = a.Source; x.Requests = a.Requests; x.Acknowledged = a.Acknowledge;
        operations.Reconcile(x.RoomId);
        return x.Id;
    }
    public Task<Guid> ReassignRoom(ReassignRoomRequest q)
    {
        var x = Find(q.RoomId, q.Data.Id);
        var dest = d.Room(q.Data.Destination);
        Require(x.Status is "Confirmed" or "Held" && dest.Id != q.RoomId &&
            Available(dest, x.Arrival, x.Departure, x.Adults, x.Children), "ย้ายการจองไม่ได้");
        AcceptWarning(dest.Id, q.Data.Acknowledge); Expire(dest.Id);
        x.RoomId = dest.Id; x.Acknowledged = q.Data.Acknowledge; x.Waiting = false;
        writer.Touch(dest.Id); operations.Reconcile(q.RoomId); operations.Reconcile(dest.Id);
        return Task.FromResult(x.Id);
    }
    private static void Reason(string text) => Require(!string.IsNullOrWhiteSpace(text) && text.Length <= 500, "กรุณาระบุเหตุผล", 400);
    public Task<Guid> RequestCancellation(RequestCancellationRequest q)
    {
        var x = Find(q.RoomId, q.Data.Id);
        Require(x.Status == "Confirmed" && x.Cancellation == null, "ส่งคำขอไม่ได้");
        Reason(q.Data.Reason);
        x.Cancellation = q.Data.Reason;
        return Task.FromResult(x.Id);
    }
    public Task<Guid> DecideCancellation(DecideCancellationRequest q)
    {
        var x = Find(q.RoomId, q.Data.Id);
        Require(x.Status == "Confirmed" && (q.Data.Approve || x.Cancellation != null), "ไม่พบการจอง");
        Reason(q.Data.Reason);
        x.Decisions = [.. x.Decisions, $"{d.Actor} {q.Data.Approve} {x.Cancellation} {q.Data.Reason}"];
        x.Cancellation = null;
        if (q.Data.Approve) x.Status = "Cancelled";
        operations.Reconcile(x.RoomId);
        return Task.FromResult(x.Id);
    }
}
