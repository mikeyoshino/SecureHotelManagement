using System.Text.Json.Serialization;

namespace SecureManagement.Contracts.Rooms;

public sealed record BoardFilter
{
    public const int PageSize = 8;

    public string? Search { get; set; }
    public Guid? Building { get; set; }
    public Guid? Floor { get; set; }
    public string? Status { get; set; }
    public string? Queue { get; set; }
    public int Page { get; set; } = 1;
    public bool Tiles { get; set; }
}
public sealed record BoardRow
{
    public Guid Id { get; init; }
    public long Version { get; init; }
    public string Number { get; init; } = "";
    public string Type { get; init; } = "";
    public Guid? BuildingId { get; init; }
    public Guid? FloorId { get; init; }
    public string Location { get; init; } = "";
    public int Adults { get; init; }
    public int Children { get; init; }
    public string Cleaning { get; init; } = "Dirty";
    public string Mode { get; init; } = "InService";
    public bool Configured { get; init; }
    public bool Active { get; init; }
    public bool Ready { get; init; }
    public bool Occupied { get; init; }
    public bool Dnd { get; init; }
    public bool DueOut { get; init; }
    public bool Overdue { get; init; }
    public bool Urgent { get; init; }
    public bool Review { get; init; }
    public string? Worker { get; init; }
    public string? Task { get; init; }
    public string? Defect { get; init; }
    public bool Accessible { get; init; }
    public bool Smoking { get; init; }
    public bool Mine { get; init; }
}
public sealed record BoardCounts(int All, int Ready, int Occupied, int Waiting, int Cleaning, int Review);
public sealed record LocationChoice(Guid BuildingId, string Building, Guid FloorId, string Floor);
public sealed record BoardResponse(BoardRow[] Rows, BoardCounts Counts, int Total, int Page)
{
    public string Hotel { get; init; } = "";
    public string StaffName { get; init; } = "";
    public string Revision { get; init; } = "";
    public string[] Capabilities { get; init; } = [];
    public LocationChoice[] Locations { get; init; } = [];
    public DateOnly Today { get; init; }
}
public sealed record RevisionResponse(string Revision);
public sealed record RoomDrawer(BoardRow Room, string[] Actions, DateOnly Today)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public BookingDetails[]? Reservations { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public RoomOption[]? Alternatives { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public RepairDetails[]? Repairs { get; init; }
    public StaffChoice[] Workers { get; init; } = [];
    public DateOnly? Estimate { get; init; }
    public string? Warning { get; init; }
    public bool Deferred { get; init; }
    public Guid? TicketId { get; init; }
}
public sealed record SetupResponse(SetupData Data, PolicyInput Policy);
