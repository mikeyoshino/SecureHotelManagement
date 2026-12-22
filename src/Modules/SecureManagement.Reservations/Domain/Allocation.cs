using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Reservations.Domain;

public sealed class Allocation
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public Guid RoomId { get; set; }
    public Guid GroupId { get; init; }
    public Guid GuestId { get; set; }
    public DateOnly Arrival { get; set; }
    public DateOnly Departure { get; set; }
    public DateTimeOffset? Expires { get; init; }
    public string Status { get; set; } = "Confirmed";
    public string Source { get; set; } = "";
    public string Requests { get; set; } = "";
    public int Adults { get; set; }
    public int Children { get; set; }
    public decimal Rate { get; init; }
    public bool Vip { get; set; }
    public bool Waiting { get; set; }
    public bool Acknowledged { get; set; }
    public string? Cancellation { get; set; }
    public string[] Decisions { get; set; } = [];
    public bool Active(DateTimeOffset now) => Status is "Confirmed" or "InHouse" || (Status == "Held" && Expires > now);
    public bool Overlaps(DateOnly start, DateOnly end) => Arrival < end && Departure > start;
}
