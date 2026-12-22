namespace SecureManagement.Contracts.Rooms;
public sealed record RequestCancellationRequest(Guid RoomId, WriteStamp Stamp, BookingInput Data) : ReservationsRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/request-cancellation";
}
