namespace SecureManagement.Contracts.Rooms;
public sealed record HoldRoomsRequest(Guid RoomId, WriteStamp Stamp, BookingInput Data) : ReservationsRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/hold-rooms";
}
