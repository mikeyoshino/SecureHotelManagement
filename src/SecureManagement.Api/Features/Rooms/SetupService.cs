using Microsoft.EntityFrameworkCore;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Rooms.Domain;
using SecureManagement.SharedKernel.Tenancy;
using static SecureManagement.SharedKernel.Tenancy.OperationFailure;

namespace SecureManagement.Api.Features.Rooms;

public sealed class SetupService(HotelData d, RoomWriter writer)
{
    public async Task<SetupResponse> ReadAsync(CancellationToken ct)
    {
        await d.LoadAsync(ct);
        Require(d.Has(StaffPermissions.Setup), "ไม่มีสิทธิ์", 403);
        var links = await d.Inventory.Set<RoomLink>().ToArrayAsync(ct);
        var data = new SetupData(
            d.Buildings.Values.OrderBy(x => x.Order).Select(x => new SetupItem { Id = x.Id, Name = x.Name, Order = x.Order }).ToArray(),
            d.Floors.Values.OrderBy(x => x.Order).Select(x => new SetupItem { Id = x.Id, Name = x.Name, Order = x.Order, BuildingId = x.BuildingId }).ToArray(),
            d.Types.Values.Select(x => new SetupItem { Id = x.Id, Name = x.Name, Beds = x.Beds, Adults = x.Adults, Children = x.Children, Rate = x.Rate, Amenities = x.Amenities }).ToArray(),
            d.Amenities.Values.Select(x => new SetupItem { Id = x.Id, Name = x.Name }).ToArray(),
            d.Rooms.Values.OrderBy(x => x.Number).Select(r => new RoomInput
            {
                Id = r.Id,
                Number = r.Number,
                FloorId = r.FloorId ?? default,
                TypeId = r.TypeId ?? default,
                Adults = r.Adults,
                Children = r.Children,
                Rate = r.Rate,
                Amenities = r.Amenities,
                Active = r.Active,
                Smoking = r.Smoking,
                Accessible = r.Accessible,
                Notes = r.Notes,
                Connected = links.Where(l => l.First == r.Id || l.Second == r.Id).Select(l => l.First == r.Id ? l.Second : l.First).ToArray()
            }).ToArray(), d.Rooms.Values.Select(x => new RoomVersion(x.Id, x.Version)).ToArray(), d.Settings.Revision);
        var p = d.Policy;
        return new(data, new() { Mode = p.Mode, Types = p.Types, Vip = p.Vip, Repair = p.Repair, Revision = p.Revision });
    }

    private void Change(IRoomWrite request)
    {
        Require(request.Stamp.Revision == d.Settings.Revision, "การตั้งค่าเปลี่ยนไปแล้ว");
        if (d.Inventory.Entry(d.Settings).State == EntityState.Detached) d.Inventory.Add(d.Settings);
        d.Settings.Revision++;
    }
    private T Item<T>(IRoomWrite request, SetupItem input, Dictionary<Guid, T> items, T fresh) where T : class, IHotelItem
    {
        Change(request);
        Require(!string.IsNullOrWhiteSpace(input.Name) && input.Name.Length <= 100, "ระบุชื่อ", 400);
        if (input.Id != default) return items.GetValueOrDefault(input.Id) ?? throw Missing();
        d.Inventory.Add(fresh);
        return fresh;
    }
    public Task<Guid> SaveBuilding(SaveBuildingRequest q)
    {
        var x = Item(q, q.Data, d.Buildings, new Building { TenantId = d.Hotel });
        x.Name = q.Data.Name.Trim(); x.Order = q.Data.Order;
        foreach (var r in d.Rooms.Values.Where(r => r.FloorId.HasValue && d.Floors[r.FloorId.Value].BuildingId == x.Id)) writer.Touch(r.Id);
        return Task.FromResult(x.Id);
    }
    public Task<Guid> SaveFloor(SaveFloorRequest q)
    {
        if (!d.Buildings.ContainsKey(q.Data.BuildingId)) throw Missing();
        var x = Item(q, q.Data, d.Floors, new Floor { TenantId = d.Hotel });
        x.Name = q.Data.Name.Trim(); x.Order = q.Data.Order; x.BuildingId = q.Data.BuildingId;
        foreach (var r in d.Rooms.Values.Where(r => r.FloorId == x.Id)) writer.Touch(r.Id);
        return Task.FromResult(x.Id);
    }
    public Task<Guid> SaveAmenity(SaveAmenityRequest q)
    {
        var x = Item(q, q.Data, d.Amenities, new Amenity { TenantId = d.Hotel });
        x.Name = q.Data.Name.Trim();
        return Task.FromResult(x.Id);
    }
    private void CheckAmenities(Guid[]? amenities)
    {
        Require(amenities != null && amenities.All(d.Amenities.ContainsKey) && amenities.Distinct().Count() == amenities.Length, "สิ่งอำนวยความสะดวกไม่ถูกต้อง", 400);
    }
    private static void Limits(int adults, int children, decimal rate)
    {
        Require(adults is > 0 and <= 100 && children is >= 0 and <= 100 && rate is >= 0 and <= 100000000 && decimal.Round(rate, 2) == rate, "จำนวนคนหรือราคาไม่ถูกต้อง", 400);
    }
    private void Check(Room x)
    {
        var c = d.Capacity(x);
        Limits(c.Adults, c.Children, c.Rate);
        Require(!d.Active(x.Id).Any(a => a.Adults > c.Adults || a.Children > c.Children), "ความจุน้อยกว่าการจองที่มีอยู่");
        if (!x.Active) Require(!d.Active(x.Id).Any() && !d.Stays.ContainsKey(x.Id) && !d.Closures.ContainsKey(x.Id) &&
            d.Jobs.GetValueOrDefault(x.Id)?.Closed != false, "ห้องยังมีงานหรือการจอง");
        writer.Touch(x.Id);
    }
    public Task<Guid> SaveRoomType(SaveRoomTypeRequest q)
    {
        var a = q.Data;
        Limits(a.Adults, a.Children, a.Rate); CheckAmenities(a.Amenities);
        Require(!string.IsNullOrWhiteSpace(a.Beds) && a.Beds.Length <= 200, "ระบุเตียง", 400);
        var x = Item(q, a, d.Types, new RoomType { TenantId = d.Hotel });
        x.Name = a.Name.Trim(); x.Beds = a.Beds; x.Adults = a.Adults; x.Children = a.Children; x.Rate = a.Rate; x.Amenities = a.Amenities;
        foreach (var r in d.Rooms.Values.Where(r => r.TypeId == x.Id)) Check(r);
        return Task.FromResult(x.Id);
    }
    public Task<Guid> RemoveSetupItem(RemoveSetupItemRequest q)
    {
        Change(q);
        var id = q.Data.Id;
        Require(!d.Policy.Types.Contains(id) && !d.Rooms.Values.Any(x => x.Amenities?.Contains(id) == true || x.TypeId == id || x.FloorId == id)
            && !d.Types.Values.Any(x => x.Amenities.Contains(id)) && !d.Floors.Values.Any(x => x.BuildingId == id), "รายการนี้ถูกใช้งานอยู่");
        object? item = (object?)d.Buildings.GetValueOrDefault(id) ?? (object?)d.Floors.GetValueOrDefault(id)
            ?? (object?)d.Types.GetValueOrDefault(id) ?? d.Amenities.GetValueOrDefault(id);
        d.Inventory.Remove(item ?? throw Missing());
        return Task.FromResult(id);
    }
    public async Task<Guid> SaveRoom(SaveRoomRequest q)
    {
        Change(q);
        var a = q.Data;
        if (!d.Types.ContainsKey(a.TypeId) || !d.Floors.ContainsKey(a.FloorId)) throw Missing();
        Require(Room.Normalize(a.Number) is { Length: > 0 and <= 32 } number && !number.Any(char.IsControl) &&
            a.Notes is { Length: <= 1000 } && a.Connected != null, "ตรวจสอบเลขห้องและหมายเหตุ", 400);
        if (a.Amenities != null) CheckAmenities(a.Amenities);
        var x = a.Id == default ? Room.Create(d.Hotel, a.Number) : d.Room(a.Id);
        if (a.Id == default) { d.Inventory.Add(x); d.Rooms.Add(x.Id, x); }
        if (!a.Active || x.TypeId != a.TypeId)
            Require(!await d.Repairs.Set<Maintenance.Domain.RepairTicket>().AnyAsync(t => t.RoomId == x.Id && t.Completed == null) || a.Active, "ยังมีงานซ่อม");
        x.Configure(a); Check(x);
        var ids = a.Connected!;
        Require(!ids.Contains(x.Id) && ids.Distinct().Count() == ids.Length, "ห้องเชื่อมไม่ถูกต้อง", 400);
        var old = await d.Inventory.Set<RoomLink>().Where(l => l.First == x.Id || l.Second == x.Id).ToArrayAsync();
        foreach (var link in old)
        {
            var other = link.First == x.Id ? link.Second : link.First;
            if (!ids.Contains(other)) { writer.Touch(other); d.Inventory.Remove(link); }
        }
        foreach (var other in ids)
        {
            d.Room(other);
            if (old.Any(l => l.First == other || l.Second == other)) continue;
            writer.Touch(other);
            var first = x.Id.CompareTo(other) < 0;
            d.Inventory.Add(new RoomLink(Guid.NewGuid(), d.Hotel, first ? x.Id : other, first ? other : x.Id));
        }
        return x.Id;
    }
    public async Task<Guid> RetireRoom(RetireRoomRequest q)
    {
        Change(q);
        var room = d.Room(q.Data.Id);
        Require(!await d.Repairs.Set<Maintenance.Domain.RepairTicket>().AnyAsync(t => t.RoomId == room.Id && t.Completed == null), "ยังมีงานซ่อม");
        room.Active = false; Check(room);
        return room.Id;
    }
    public Task<Guid> SavePolicy(SavePolicyRequest q)
    {
        Change(q);
        var x = q.Data;
        Require(x.Revision == d.Policy.Revision, "นโยบายเปลี่ยนแล้ว");
        Require(x.Mode is "Strict" or "Standard" or "Selective" && x.Types != null && x.Types.All(d.Types.ContainsKey) &&
            (x.Mode != "Selective" || x.Vip || x.Repair || x.Types.Length > 0), "เลือกเงื่อนไขอย่างน้อยหนึ่งข้อ", 400);
        var p = d.Policy;
        if (d.Cleaning.Entry(p).State == EntityState.Detached) d.Cleaning.Add(p);
        p.Mode = x.Mode; p.Types = x.Types!; p.Vip = x.Vip; p.Repair = x.Repair; p.Revision++;
        foreach (var job in d.Jobs.Values.Where(j => !j.Closed))
        {
            job.Require(p.Evaluate(d.Room(job.RoomId).TypeId ?? default, d.VipPreparation(job.RoomId), job.PostMaintenance));
            writer.Touch(job.RoomId);
        }
        return Task.FromResult(p.Id);
    }
}
