namespace SecureManagement.Contracts.Rooms;

public sealed record RoomVersion(Guid Id, long Version);
public interface IRoomWrite
{
    Guid RoomId { get; }
    WriteStamp Stamp { get; }
}
public sealed record WriteStamp(Guid RequestId, RoomVersion[] Rooms, long Revision = 0)
{
    public static bool IsValid(WriteStamp? stamp) => stamp?.RequestId != null && stamp.RequestId != Guid.Empty &&
        stamp.Rooms != null && stamp.Rooms.All(x => x != null && x.Id != Guid.Empty && x.Version >= 0) &&
        stamp.Rooms.Select(x => x.Id).Distinct().Count() == stamp.Rooms.Length;
}
public sealed record MutationResult(Guid ResourceId, RoomVersion[] Rooms, string? Notice = null);
public sealed record Capacity(int Adults, int Children, decimal Rate, Guid[] Amenities);
public sealed record RoomInput
{
    public Guid Id { get; set; }
    public string Number { get; set; } = "";
    public Guid FloorId { get; set; }
    public Guid TypeId { get; set; }
    public int? Adults { get; set; }
    public int? Children { get; set; }
    public decimal? Rate { get; set; }
    public Guid[]? Amenities { get; set; }
    public Guid[] Connected { get; set; } = [];
    public bool Accessible { get; set; }
    public bool Smoking { get; set; }
    public string Notes { get; set; } = "";
    public bool Active { get; set; } = true;
}
public sealed record SetupItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public int Order { get; set; }
    public Guid BuildingId { get; set; }
    public string Beds { get; set; } = "";
    public int Adults { get; set; } = 2;
    public int Children { get; set; }
    public decimal Rate { get; set; }
    public Guid[] Amenities { get; set; } = [];
}
public sealed record SetupData(SetupItem[] Buildings, SetupItem[] Floors, SetupItem[] Types, SetupItem[] Amenities,
    RoomInput[] Rooms, RoomVersion[] Versions, long Revision);
