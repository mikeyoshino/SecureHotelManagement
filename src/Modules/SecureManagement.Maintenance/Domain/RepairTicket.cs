using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Maintenance.Domain;

public sealed class RepairTicket
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public Guid RoomId { get; init; }
    public Guid Reporter { get; init; }
    public DateTimeOffset Reported { get; init; }
    public string Issue { get; init; } = "";
    public string Equipment { get; init; } = "";
    public string Team { get; init; } = "";
    public string Notes { get; init; } = "";
    public bool Urgent { get; init; }
    public DateTimeOffset? Completed { get; set; }
}
