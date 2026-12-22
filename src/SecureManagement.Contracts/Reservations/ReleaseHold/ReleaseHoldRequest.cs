namespace SecureManagement.Contracts.Rooms;
public sealed record ReleaseHoldRequest(Guid RoomId, WriteStamp Stamp, BookingInput Data) : ReservationsRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/release-hold";
}
