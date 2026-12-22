namespace SecureManagement.Contracts.Rooms;
public sealed record DecideCancellationRequest(Guid RoomId, WriteStamp Stamp, BookingInput Data) : ReservationsRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/decide-cancellation";
}
