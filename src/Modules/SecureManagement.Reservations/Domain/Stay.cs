using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Reservations.Domain;

public sealed class Stay
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public Guid RoomId { get; init; }
    public Guid AllocationId { get; init; }
    public DateTimeOffset Arrived { get; init; }
    public DateTimeOffset? Ended { get; set; }
    public DateOnly Departure { get; set; }
    public TimeOnly? Late { get; set; }
    public bool Dnd { get; set; }
    public bool Verified { get; init; }
    public bool Terms { get; init; }
    public bool Acknowledged { get; init; }
    public string MoveReason { get; set; } = "";
    public string? Settlement { get; set; }
    public bool ChecksComplete { get; set; }
    public bool Overdue(DateTime local, TimeOnly checkout) => Ended == null && local >= Departure.ToDateTime(Late ?? checkout);
    public bool Blocks(DateOnly night, DateTime local, TimeOnly checkout) =>
        Overdue(local, checkout) && night == DateOnly.FromDateTime(local);
}
