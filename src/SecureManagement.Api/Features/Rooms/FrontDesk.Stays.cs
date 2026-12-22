using SecureManagement.Contracts.Rooms;
using SecureManagement.Reservations.Domain;
using SecureManagement.SharedKernel.Tenancy;
using static SecureManagement.SharedKernel.Tenancy.OperationFailure;

namespace SecureManagement.Api.Features.Rooms;

public sealed partial class FrontDesk
{
    private Allocation Arrival(Guid room, Guid id)
    {
        var x = Find(room, id);
        Require(x.Status == "Confirmed" && x.Arrival <= d.Today && x.Departure > d.Today, "อยู่นอกช่วงเข้าพัก");
        return x;
    }
    public Task<Guid> QueueArrival(QueueArrivalRequest q)
    {
        var x = Arrival(q.RoomId, q.Data.Id);
        Require(!d.Ready(d.Room(q.RoomId)), "ห้องพร้อมเข้าแล้ว");
        x.Waiting = true;
        if (d.Jobs.GetValueOrDefault(q.RoomId) is { Closed: false } job) job.Urgent = true;
        else if (!d.Stays.ContainsKey(q.RoomId) && d.Mode(q.RoomId) == "InService") operations.Turnover(q.RoomId).Urgent = true;
        return Task.FromResult(x.Id);
    }
    private Stay Admit(Allocation x, StayInput a)
    {
        var id = x.RoomId;
        var room = d.Room(id);
        Require(!d.Stays.ContainsKey(id) && d.Jobs.GetValueOrDefault(id)?.State == "Clean" &&
            Available(room, d.Today, x.Departure, x.Adults, x.Children, x.Id), "ห้องยังไม่พร้อม");
        AcceptWarning(id, a.Acknowledge);
        var stay = new Stay
        {
            TenantId = d.Hotel,
            RoomId = id,
            AllocationId = x.Id,
            Departure = x.Departure,
            Arrived = d.Now,
            Verified = true,
            Terms = true,
            Acknowledged = a.Acknowledge
        };
        d.Stays.Add(id, stay); d.Bookings.Add(stay);
        x.Status = "InHouse"; x.Waiting = false;
        return stay;
    }
    public Task<Guid> CheckIn(CheckInRequest q)
    {
        var x = Arrival(q.RoomId, q.Data.Id);
        Require(q.Data.Verified && q.Data.Terms, "ยืนยันตัวตนและเงื่อนไขก่อน", 400);
        Require(!d.Stays.ContainsKey(q.RoomId), "ยังมีผู้เข้าพัก");
        if (d.Jobs.GetValueOrDefault(q.RoomId) is { State: "Clean", Inspector: null } &&
            d.Policy.Mode == "Selective" && d.Policy.Vip && x.Vip)
        {
            operations.Turnover(q.RoomId, reviewOnly: true);
            writer.Notice = "รอตรวจห้องก่อนเช็กอิน";
            return Task.FromResult(x.Id);
        }
        return Task.FromResult(Admit(x, q.Data).Id);
    }
    private Stay Current(Guid room, Guid allocation)
    {
        if (!d.Stays.TryGetValue(room, out var stay) || stay.AllocationId != allocation) throw Missing();
        return stay;
    }
    public Task<Guid> SetDnd(SetDndRequest q)
    {
        var stay = Current(q.RoomId, q.Data.Id);
        stay.Dnd = q.Data.Dnd;
        return Task.FromResult(stay.Id);
    }
    public Task<Guid> ChangeDeparture(ChangeDepartureRequest q)
    {
        var stay = Current(q.RoomId, q.Data.Id);
        var x = Find(q.RoomId, q.Data.Id);
        var end = q.Data.Departure;
        Require(end >= d.Today && end > x.Arrival && end.DayNumber - x.Arrival.DayNumber <= 60 &&
            end.ToDateTime(q.Data.Late ?? d.Settings.Checkout) > d.Local &&
            Available(d.Room(q.RoomId), x.Arrival, end, x.Adults, x.Children, x.Id), "วันออกไม่ว่างหรือไม่ถูกต้อง");
        Expire(q.RoomId);
        x.Departure = stay.Departure = end; stay.Late = q.Data.Late;
        return Task.FromResult(stay.Id);
    }
    private void Depart(Stay stay)
    {
        stay.Ended = d.Now; stay.Dnd = false; d.Stays.Remove(stay.RoomId);
        var job = operations.Turnover(stay.RoomId);
        job.Urgent = d.Active(stay.RoomId).Any(x => x.Waiting);
    }
    public Task<Guid> MoveGuest(MoveGuestRequest q)
    {
        var a = q.Data;
        Reason(a.Reason);
        var old = Current(q.RoomId, a.Id);
        var x = Find(q.RoomId, a.Id);
        var target = d.Room(a.Destination);
        Require(target.Id != old.RoomId && !d.Stays.ContainsKey(target.Id) && x.Departure > d.Today && Available(target, d.Today, x.Departure, x.Adults, x.Children), "ตรวจสอบห้องปลายทางและวันออก");
        writer.Touch(target.Id);
        Expire(target.Id); AcceptWarning(target.Id, a.Acknowledge);
        if (x.Vip && d.Policy.Mode == "Selective" && d.Policy.Vip && d.Jobs.GetValueOrDefault(target.Id) is { State: "Clean", Inspector: null })
        {
            operations.Turnover(target.Id, reviewOnly: true);
            writer.Notice = "รอตรวจห้องปลายทางก่อนย้าย"; return Task.FromResult(old.Id);
        }
        x.RoomId = target.Id; x.Arrival = d.Today;
        var next = Admit(x, a); next.Late = old.Late;
        old.MoveReason = a.Reason;
        Depart(old);
        return Task.FromResult(next.Id);
    }
    public Task<Guid> CheckOut(CheckOutRequest q)
    {
        var a = q.Data;
        var stay = Current(q.RoomId, a.Id);
        Require(a.Balance && a.Minibar && a.Keys && a.Deposit && !string.IsNullOrWhiteSpace(a.Settlement)
            && a.Settlement.Length <= 80 && a.Settlement.Count(char.IsDigit) < 13, "ตรวจสอบรายการและอ้างอิงการชำระเงินภายนอก");
        stay.Settlement = a.Settlement.Trim(); stay.ChecksComplete = true;
        Find(q.RoomId, a.Id).Status = "Completed";
        Depart(stay);
        return Task.FromResult(stay.Id);
    }
}
