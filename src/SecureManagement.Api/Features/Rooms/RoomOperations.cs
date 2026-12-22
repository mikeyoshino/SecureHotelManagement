using Microsoft.EntityFrameworkCore;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Housekeeping.Domain;
using SecureManagement.Maintenance.Domain;
using SecureManagement.SharedKernel.Tenancy;
using static SecureManagement.SharedKernel.Tenancy.OperationFailure;

namespace SecureManagement.Api.Features.Rooms;

public sealed class RoomOperations(HotelData d, RoomWriter writer)
{
    public InspectionDecision Decision(Guid id, bool post) => d.Policy.Evaluate(d.Room(id).TypeId ?? default,
        d.VipPreparation(id), post);

    public CleaningJob Turnover(Guid id, bool post = false, bool reviewOnly = false)
    {
        var room = d.Room(id);
        Require(room.Active && room.Configured && d.Mode(id) != "OOO", "ห้องนี้ยังทำความสะอาดไม่ได้");
        var old = d.Jobs.GetValueOrDefault(id);
        if (old is { Closed: false })
        {
            old.Closed = true;
            old.State = "Superseded";
            old.History = [.. old.History, "Superseded by turnover"];
            post |= old.PostMaintenance;
        }
        foreach (var pending in d.Deferred.Where(c => c.RoomId == id && !d.Stays.ContainsKey(id))) post |= pending.TakeDeferred();
        var job = new CleaningJob { TenantId = d.Hotel, RoomId = id, Created = d.Now, PostMaintenance = post, Predecessor = old?.Id };
        if (reviewOnly && old != null)
        {
            job.Workers = old.Workers; job.Submitter = old.Submitter; job.Assignee = old.Submitter;
            job.State = "PendingInspection"; job.ReviewRequired = true;
        }
        job.Require(Decision(id, post));
        d.Jobs[id] = job; d.Cleaning.Add(job);
        writer.Touch(id);
        return job;
    }
    public void Reconcile(Guid id)
    {
        if (d.Stays.ContainsKey(id) || !d.Jobs.TryGetValue(id, out var job)) return;
        var decision = Decision(id, job.PostMaintenance);
        if (!job.Closed) job.Require(decision);
        else if (job.State == "Clean" && job.Inspector == null && decision.Reasons.Contains("VIP"))
            Turnover(id, reviewOnly: true);
    }
    private CleaningJob Job(Guid id)
    {
        Require(d.Mode(id) != "OOO", "ห้องปิดซ่อม");
        return d.Jobs.GetValueOrDefault(id) is { Closed: false } job ? job : throw Missing();
    }
    public Task<Guid> SendToCleaning(SendToCleaningRequest q)
    {
        Require(d.Jobs.GetValueOrDefault(q.RoomId)?.Closed != false, "มีงานอยู่แล้ว");
        var job = Turnover(q.RoomId);
        job.Urgent = q.Data.Urgent;
        return Task.FromResult(job.Id);
    }
    public Task<Guid> AssignWorker(AssignWorkerRequest q)
    {
        var a = q.Data;
        if (!d.Workers.Any(x => x.Id == a.Worker)) throw Missing();
        Require(!string.IsNullOrWhiteSpace(a.Task) && a.Task.Length <= 300 && a.Reason is { Length: <= 500 }, "ระบุรายละเอียดงาน", 400);
        var job = d.Jobs.GetValueOrDefault(q.RoomId) is { Closed: false } ? Job(q.RoomId) : Turnover(q.RoomId);
        Require(job.State != "Cleaning" || a.Confirm, "ยืนยันการเปลี่ยนผู้รับผิดชอบ");
        job.Assign(a.Worker, a.Reason!);
        job.Task = a.Task.Trim(); job.Urgent = a.Urgent;
        return Task.FromResult(job.Id);
    }
    public Task<Guid> StartCleaning(StartCleaningRequest q)
    {
        var job = Job(q.RoomId); job.Start(d.Actor, d.Dnd(q.RoomId));
        return Task.FromResult(job.Id);
    }
    public Task<Guid> FinishCleaning(FinishCleaningRequest q)
    {
        var job = Job(q.RoomId);
        job.Require(Decision(q.RoomId, job.PostMaintenance));
        job.Finish(d.Actor, d.Dnd(q.RoomId));
        return Task.FromResult(job.Id);
    }
    public Task<Guid> InspectRoom(InspectRoomRequest q)
    {
        var job = Job(q.RoomId);
        Require(!d.Dnd(q.RoomId), "ห้ามรบกวน");
        job.Inspect(d.Actor, q.Data.Pass, q.Data.Reason);
        return Task.FromResult(job.Id);
    }
    private RepairTicket Report(Guid id, RepairInput a)
    {
        Require(!string.IsNullOrWhiteSpace(a.Issue) && !string.IsNullOrWhiteSpace(a.Team) &&
            a.Issue.Length <= 500 && a.Team.Length <= 100 && a.Equipment is { Length: <= 200 } && a.Notes is { Length: <= 1000 }, "ระบุปัญหาและทีมงาน", 400);
        var ticket = new RepairTicket
        {
            TenantId = d.Hotel,
            RoomId = id,
            Reporter = d.Actor,
            Reported = d.Now,
            Issue = a.Issue,
            Team = a.Team,
            Equipment = a.Equipment!,
            Urgent = a.Urgent,
            Notes = a.Notes!
        };
        d.Repairs.Add(ticket);
        return ticket;
    }
    public Task<Guid> ReportRepair(ReportRepairRequest q) => Task.FromResult(Report(q.RoomId, q.Data).Id);
    private async Task<RepairTicket> Ticket(Guid id, Guid ticket) =>
        await d.Repairs.Set<RepairTicket>().SingleOrDefaultAsync(x => x.RoomId == id && x.Id == ticket) ?? throw Missing();
    public async Task<Guid> CompleteRepair(CompleteRepairRequest q)
    {
        var ticket = await Ticket(q.RoomId, q.Data.TicketId);
        Require(ticket.Completed == null, "ซ่อมเสร็จแล้ว");
        ticket.Completed = d.Now;
        return ticket.Id;
    }
    public async Task<Guid> CloseRoom(CloseRoomRequest q)
    {
        var id = q.RoomId;
        var a = q.Data;
        Require(a.Mode is "OOO" or "OOS" && a.Estimate >= d.Today && !string.IsNullOrWhiteSpace(a.Reason) && a.Reason.Length <= 500, "ตรวจสอบประเภท เหตุผล และวันที่", 400);
        Require(d.Room(id).Active && !d.Stays.ContainsKey(id) && !d.Closures.ContainsKey(id), "ห้องไม่ว่างหรือปิดแล้ว");
        Require(a.Mode != "OOO" || !d.Active(id).Any(), "พบการจอง กรุณาให้แผนกต้อนรับย้ายห้องก่อน");
        var ticket = a.TicketId == default ? Report(id, a) : await Ticket(id, a.TicketId);
        Require(ticket.Completed == null, "งานเสร็จแล้ว");
        var closure = new Closure { TenantId = d.Hotel, RoomId = id, Mode = a.Mode, TicketId = ticket.Id, Reason = a.Reason, Estimate = a.Estimate };
        d.Closures.Add(id, closure); d.Repairs.Add(closure);
        if (a.Mode == "OOO" && d.Jobs.GetValueOrDefault(id) is { Closed: false } job)
        {
            job.Suspended = true;
            job.History = [.. job.History, "OOO: " + a.Reason];
        }
        return closure.Id;
    }
    public async Task<Guid> ReturnRoom(ReturnRoomRequest q)
    {
        var id = q.RoomId;
        Require(q.Data.Confirm, "ยืนยันการคืนห้อง", 400);
        if (!d.Closures.Remove(id, out var closure)) throw Missing();
        closure.Return((await Ticket(id, closure.TicketId)).Completed.HasValue, d.Stays.ContainsKey(id));
        if (!closure.Deferred) Turnover(id, true);
        return closure.Id;
    }
}
