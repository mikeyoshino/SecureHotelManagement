namespace SecureManagement.Contracts.Rooms;

public sealed record ItemKey(Guid Id);
public sealed record PolicyInput
{
    public string Mode { get; set; } = "Strict";
    public Guid[] Types { get; set; } = [];
    public bool Vip { get; set; }
    public bool Repair { get; set; }
    public long Revision { get; set; }
}
public sealed record WorkInput
{
    public Guid Worker { get; set; }
    public string Task { get; set; } = "ทำความสะอาด";
    public string Reason { get; set; } = "";
    public bool Urgent { get; set; }
    public bool Pass { get; set; }
    public bool Confirm { get; set; }
}
public sealed record RepairInput
{
    public Guid TicketId { get; set; }
    public string Issue { get; set; } = "";
    public string Team { get; set; } = "ช่างซ่อมบำรุง";
    public string Equipment { get; set; } = "";
    public string Notes { get; set; } = "";
    public bool Urgent { get; set; }
    public string Mode { get; set; } = "OOO";
    public string Reason { get; set; } = "";
    public DateOnly Estimate { get; set; }
    public bool Confirm { get; set; }
}
public sealed record BookingInput
{
    public Guid Id { get; set; }
    public Guid Destination { get; set; }
    public DateOnly Arrival { get; set; }
    public DateOnly Departure { get; set; }
    public int Quantity { get; set; } = 1;
    public int Adults { get; set; } = 1;
    public int Children { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Source { get; set; } = "Front desk";
    public string Requests { get; set; } = "";
    public string Reason { get; set; } = "";
    public bool Vip { get; set; }
    public bool Acknowledge { get; set; }
    public bool Approve { get; set; }
    public QuotedRoom[] Selected { get; set; } = [];
}
public sealed record StayInput
{
    public Guid Id { get; set; }
    public Guid Destination { get; set; }
    public bool Verified { get; set; }
    public bool Terms { get; set; }
    public bool Acknowledge { get; set; }
    public bool Dnd { get; set; }
    public DateOnly Departure { get; set; }
    public TimeOnly? Late { get; set; }
    public string Reason { get; set; } = "";
    public bool Balance { get; set; }
    public bool Minibar { get; set; }
    public bool Keys { get; set; }
    public bool Deposit { get; set; }
    public string Settlement { get; set; } = "";
}
public sealed record QuotedRoom(Guid Id, long Version, string Number, decimal Rate, bool Warning);
public sealed record QuoteResponse(DateOnly Arrival, DateOnly Departure, QuotedRoom[] Rooms, decimal Total, string Currency);
public sealed record BookingDetails(BookingInput Booking, string Status, DateTimeOffset? Expires, bool Waiting, string? Cancellation, RoomVersion[] Group);
public sealed record RepairDetails(Guid Id, string Issue, string Team, string Equipment, string Notes, bool Urgent, bool Complete);
public sealed record RoomOption(Guid Id, string Number, long Version, bool Ready, string Mode, int Adults, int Children);
