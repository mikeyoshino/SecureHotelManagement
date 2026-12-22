using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Maintenance.Domain;

public sealed class Closure
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public Guid RoomId { get; init; }
    public Guid TicketId { get; init; }
    public string Mode { get; init; } = "";
    public string Reason { get; init; } = "";
    public DateOnly Estimate { get; init; }
    public bool Returned { get; private set; }
    public bool Deferred { get; private set; }
    public void Return(bool completed, bool occupied)
    {
        OperationFailure.Require(completed && !Returned && (!occupied || Mode == "OOS"), "ต้องซ่อมเสร็จก่อนคืนห้อง");
        Returned = true;
        Deferred = occupied;
    }
    public bool TakeDeferred()
    {
        var pending = Deferred;
        Deferred = false;
        return pending;
    }
}
