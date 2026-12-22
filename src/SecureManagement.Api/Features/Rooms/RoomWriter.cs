using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Rooms.Domain;
using SecureManagement.SharedKernel.Tenancy;
using static SecureManagement.SharedKernel.Tenancy.OperationFailure;

namespace SecureManagement.Api.Features.Rooms;

// Runs inside HotelBehavior's transaction. The receipt and transitions commit with the operation.
public sealed class RoomWriter(HotelData data, IHttpContextAccessor http)
{
    private readonly HashSet<Guid> touched = [];
    public void Touch(Guid id) => touched.Add(id);
    public string? Notice { get; set; }

    private string State(Guid id)
    {
        var job = data.Jobs.GetValueOrDefault(id);
        return JsonSerializer.Serialize(new
        {
            Active = data.Rooms.GetValueOrDefault(id)?.Active,
            Occupied = data.Stays.ContainsKey(id),
            Dnd = data.Dnd(id),
            Mode = data.Mode(id),
            Cleaning = job?.State,
            job?.Assignee,
            Decision = job?.Decisions.LastOrDefault(),
            Review = job?.ReviewRequired,
            Reservations = data.Active(id).Select(x => new { x.Id, x.Status }).ToArray()
        });
    }

    public async Task<MutationResult> ExecuteAsync(IRoomWrite input, string capability, Func<Task<Guid>> execute, CancellationToken ct)
    {
        await data.LoadAsync(ct);
        var db = data.Inventory;
        var stamp = input.Stamp;
        if (input.RoomId != Guid.Empty) data.Room(input.RoomId);
        Require(data.Has(capability), "ไม่มีสิทธิ์", 403);
        var action = input.GetType().Name;
        var digest = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { action, input = (object)input })));
        var prior = await db.Set<CommandReceipt>().SingleOrDefaultAsync(x => x.RequestId == stamp.RequestId && x.Actor == data.Actor, ct);
        if (prior != null)
        {
            Require(prior.Digest == digest, "รหัสคำขอนี้ถูกใช้แล้ว");
            return JsonSerializer.Deserialize<MutationResult>(prior.Result)!;
        }
        var expected = stamp.Rooms.ToDictionary(x => x.Id, x => x.Version);
        var ids = expected.Keys.ToArray();
        foreach (var id in ids) data.Room(id);
        if (ids.Length > 0 && db.Database.IsRelational())
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM rooms.room WHERE id = ANY({ids}) ORDER BY id FOR UPDATE", ct);
        // Re-evaluate expiry and local day boundaries after any wait for a competing writer.
        data.RefreshTime();
        if (input.RoomId != Guid.Empty) Touch(input.RoomId);
        var before = ids.ToDictionary(id => id, State);
        var resource = await execute();
        List<RoomVersion> versions = [];
        var correlation = http.HttpContext?.TraceIdentifier ?? stamp.RequestId.ToString();
        foreach (var id in touched.Order())
        {
            var room = data.Room(id);
            if (db.Entry(room).State != EntityState.Added)
            {
                Require(expected.TryGetValue(id, out var version), "กรุณาโหลดข้อมูลล่าสุด");
                room.Advance(version);
            }
            versions.Add(new(id, room.Version));
            db.Add(new Transition(Guid.NewGuid(), data.Hotel, data.Actor, stamp.RequestId, id, data.Now, action,
                before.GetValueOrDefault(id, "{}"), State(id), correlation));
        }
        var result = new MutationResult(resource, versions.ToArray(), Notice);
        db.Audit(data.Actor, action, resource, correlation);
        db.Add(new CommandReceipt(Guid.NewGuid(), data.Hotel, data.Actor, stamp.RequestId, digest, JsonSerializer.Serialize(result)));
        return result;
    }
}
