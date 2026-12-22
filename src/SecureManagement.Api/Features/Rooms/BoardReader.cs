using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Guests.Domain;
using SecureManagement.Maintenance.Domain;
using SecureManagement.Rooms.Domain;
using static SecureManagement.Contracts.Rooms.StaffPermissions;
using static SecureManagement.SharedKernel.Tenancy.OperationFailure;

namespace SecureManagement.Api.Features.Rooms;

internal sealed record RevisionRoom(Guid Id, long Version, bool Overdue);

public sealed class BoardReader(HotelData d, RoomOperations operations)
{
    public static BoardResponse Page(BoardRow[] source, BoardFilter f)
    {
        var search = f.Search?.Trim() ?? "";
        var rows = source.Where(r => (f.Building == null || r.BuildingId == f.Building) && (f.Floor == null || r.FloorId == f.Floor) &&
            new[] { r.Number, r.Type, r.Task, r.Worker }.Any(s => s?.Contains(search, StringComparison.OrdinalIgnoreCase) == true) &&
            (f.Queue switch
            {
                "Mine" => r.Mine,
                "Inspect" => r.Cleaning == "PendingInspection",
                "Assign" => r.Active && r.Configured && r.Cleaning != "Clean" && r.Mode != "OOO",
                _ => true
            })).ToArray();
        if (f.Queue == "Mine") rows = rows.OrderByDescending(r => r.Urgent).ToArray();
        var counts = new BoardCounts(rows.Length, rows.Count(r => r.Ready), rows.Count(r => r.Occupied),
            rows.Count(r => r.Cleaning is "Dirty" or "Rework"), rows.Count(r => r.Cleaning == "Cleaning"), rows.Count(r => r.Cleaning == "PendingInspection"));
        var filtered = rows.Where(r => f.Status switch
        {
            null or "" or "All" => true,
            "Ready" => r.Ready,
            "Occupied" => r.Occupied,
            "Waiting" => r.Cleaning is "Dirty" or "Rework",
            "InProgress" => r.Cleaning is "Dirty" or "Rework" or "Cleaning",
            "Overdue" => r.Overdue,
            "Inactive" => !r.Active,
            "Incomplete" => !r.Configured,
            _ => r.Mode == f.Status || r.Cleaning == f.Status
        }).ToArray();
        var page = Math.Clamp(f.Page, 1, 1 + Math.Max(0, filtered.Length - 1) / BoardFilter.PageSize);
        return new(f.Tiles ? filtered : filtered.Skip((page - 1) * BoardFilter.PageSize).Take(BoardFilter.PageSize).ToArray(), counts, filtered.Length, page);
    }
    private BoardRow Row(Room r)
    {
        var id = r.Id;
        var floor = d.Floors.GetValueOrDefault(r.FloorId ?? default);
        var building = d.Buildings.GetValueOrDefault(floor?.BuildingId ?? default);
        var job = d.Jobs.GetValueOrDefault(id);
        var stay = d.Stays.GetValueOrDefault(id);
        var overdue = stay?.Overdue(d.Local, d.Settings.Checkout) == true;
        var c = d.Capacity(r);
        return new BoardRow
        {
            Id = id,
            Version = r.Version,
            Number = r.Number,
            Type = d.Types.GetValueOrDefault(r.TypeId ?? default)?.Name ?? "—",
            FloorId = r.FloorId,
            BuildingId = building?.Id,
            Location = floor == null ? "—" : $"{building?.Name} · {floor.Name}",
            Adults = c.Adults,
            Children = c.Children,
            Cleaning = job?.State ?? "Dirty",
            Mode = d.Mode(id),
            Active = r.Active,
            Configured = r.Configured,
            Occupied = stay != null,
            Dnd = d.Dnd(id),
            Ready = d.Ready(r),
            DueOut = stay?.Departure == d.Today && !overdue,
            Overdue = overdue,
            Worker = d.Workers.FirstOrDefault(w => w.Id == job?.Assignee)?.Name,
            Task = job?.Closed == false ? job.Task : null,
            Defect = job?.State == "Rework" ? job.Reason : null,
            Review = job?.Closed == false && (job.ReviewRequired || operations.Decision(id, job.PostMaintenance).Required),
            Urgent = job?.Urgent == true,
            Accessible = r.Accessible,
            Smoking = r.Smoking,
            Mine = job?.Assignee == d.Actor
        };
    }
    internal static string Digest(DateOnly today, IReadOnlySet<string> permissions, IEnumerable<RevisionRoom> rooms,
        IEnumerable<Guid> expiryIds, StaffChoice[] workers, long config)
    {
        var value = new
        {
            today,
            Roles = permissions.Order(),
            Rooms = rooms.OrderBy(x => x.Id),
            Expiries = expiryIds.Order(),
            Workers = workers.OrderBy(x => x.Id),
            config
        };
        return Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));
    }
    private string Revision() => Digest(d.Today, d.Permissions,
        d.Rooms.Values.Select(r => new RevisionRoom(r.Id, r.Version,
            d.Stays.GetValueOrDefault(r.Id)?.Overdue(d.Local, d.Settings.Checkout) == true)),
        d.Has(StaffPermissions.Guests) ? d.Allocations.Where(x => x.Status == "Held" && x.Active(d.Now)).Select(x => x.Id) : [],
        d.Has(Assign) ? d.Workers : [], d.Has(Setup) ? d.Settings.Revision : 0);

    public async Task<RevisionResponse> RevisionAsync(CancellationToken ct) => new(await d.RevisionAsync(ct));
    public async Task<BoardResponse> BoardAsync(BoardFilter f, CancellationToken ct)
    {
        await d.LoadAsync(ct);
        if (d.Has(Assigned)) f = f with { Queue = "Mine" };
        Require((f.Queue != "Assign" || d.Has(Assign)) && (f.Queue != "Inspect" || d.Has(Inspect)) &&
            (f.Queue != "Mine" || d.Has(Work)), "ไม่มีสิทธิ์", 403);
        var rows = d.Rooms.Values.OrderBy(x => d.Buildings.GetValueOrDefault(d.Floors.GetValueOrDefault(x.FloorId ?? default)?.BuildingId ?? default)?.Order)
            .ThenBy(x => x.FloorId.HasValue ? d.Floors[x.FloorId.Value].BuildingId : default)
            .ThenBy(x => d.Floors.GetValueOrDefault(x.FloorId ?? default)?.Order).ThenBy(x => x.FloorId)
            .ThenBy(x => x.Number, StringComparer.Ordinal).ThenBy(x => x.Id).Select(Row).ToArray();
        return Page(rows, f) with
        {
            Hotel = d.HotelName,
            StaffName = d.StaffName,
            Capabilities = d.Permissions.ToArray(),
            Today = d.Today,
            Revision = Revision(),
            Locations = rows.Where(x => x.FloorId != null).DistinctBy(x => x.FloorId).Select(x => new LocationChoice(x.BuildingId!.Value,
                d.Buildings[x.BuildingId.Value].Name, x.FloorId!.Value, d.Floors[x.FloorId.Value].Name)).ToArray()
        };
    }
    private IEnumerable<string> Actions(BoardRow r)
    {
        var job = d.Jobs.GetValueOrDefault(r.Id);
        if (d.Has(Setup)) yield return "SaveRoom";
        if (!r.Active || !r.Configured) yield break;
        if (d.Has(Report)) yield return "ReportRepair";
        if (d.Has(Repair))
        {
            yield return "CompleteRepair";
            if (!r.Occupied && r.Mode == "InService") yield return "CloseRoom";
            if (r.Mode != "InService") yield return "ReturnRoom";
        }
        if (r.Mode == "OOO") yield break;
        if (d.Has(Assign) && r.Cleaning != "PendingInspection")
        {
            if (job?.Closed != false) yield return "SendToCleaning";
            yield return "AssignWorker";
        }
        if (!r.Dnd && r.Mine && d.Has(Work) && r.Cleaning != "PendingInspection")
            yield return r.Cleaning == "Cleaning" ? "FinishCleaning" : "StartCleaning";
        if (!r.Dnd && d.Has(Inspect) && job?.CanInspect(d.Actor) == true) yield return "InspectRoom";
        if (!d.Has(StaffPermissions.Guests)) yield break;
        if (!r.Occupied) yield return "Book";
        if (d.Has(Cancel)) yield return "DecideCancellation";
    }
    public async Task<RoomDrawer> DrawerAsync(Guid id, CancellationToken ct)
    {
        await d.LoadAsync(ct);
        var row = Row(d.Room(id));
        var closure = d.Closures.GetValueOrDefault(id);
        var model = new RoomDrawer(row, Actions(row).ToArray(), d.Today)
        {
            Workers = d.Has(Assign) ? d.Workers : [],
            Warning = d.Has(StaffPermissions.Guests) || d.Has(Repair) ? closure?.Reason : null,
            Estimate = closure?.Estimate,
            TicketId = d.Has(Repair) ? closure?.TicketId : null,
            Deferred = d.Deferred.Any(x => x.RoomId == id),
            Repairs = d.Has(Repair) ? await d.Repairs.Set<RepairTicket>().Where(t => t.RoomId == id && (t.Completed == null || t.Id == (closure == null ? Guid.Empty : closure.TicketId)))
                .Select(t => new RepairDetails(t.Id, t.Issue, t.Team, t.Equipment, t.Notes, t.Urgent, t.Completed != null)).ToArrayAsync(ct) : null
        };
        if (!d.Has(StaffPermissions.Guests)) return model;
        var active = d.Active(id).OrderByDescending(x => x.Status == "InHouse").ToArray();
        var ids = active.Select(a => a.GuestId).ToArray();
        var guests = await d.Guests.Set<Guest>().Where(g => ids.Contains(g.Id)).ToDictionaryAsync(g => g.Id, ct);
        return model with
        {
            Reservations = active.Select(a => new BookingDetails(new BookingInput
            {
                Id = a.Id,
                Name = guests[a.GuestId].Name,
                Phone = guests[a.GuestId].Phone,
                Arrival = a.Arrival,
                Departure = a.Departure,
                Adults = a.Adults,
                Children = a.Children,
                Vip = a.Vip,
                Source = a.Source,
                Requests = a.Requests,
                Selected = d.Allocations.Where(b => b.GroupId == a.GroupId && b.Active(d.Now)).OrderByDescending(b => b.Id == a.Id)
                    .Select(b => new QuotedRoom(b.RoomId, d.Room(b.RoomId).Version, d.Room(b.RoomId).Number, b.Rate, d.Mode(b.RoomId) == "OOS")).ToArray()
            }, a.Status, a.Expires, a.Waiting, a.Cancellation,
                d.Allocations.Where(b => b.GroupId == a.GroupId && b.Active(d.Now)).Select(b => new RoomVersion(b.RoomId, d.Room(b.RoomId).Version)).Distinct().ToArray())).ToArray(),
            Alternatives = d.Rooms.Values.Where(x => x.Id != id && x.Configured && x.Active && d.Mode(x.Id) != "OOO").OrderBy(x => x.Number)
                .Select(x => new RoomOption(x.Id, x.Number, x.Version, d.Ready(x), d.Mode(x.Id), d.Capacity(x).Adults, d.Capacity(x).Children)).ToArray()
        };
    }
}
