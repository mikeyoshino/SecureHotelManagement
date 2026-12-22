namespace SecureManagement.Rooms.Features;
public interface IRoomScope
{
    Task<Guid[]?> AssignedOnlyAsync(CancellationToken ct);
}
