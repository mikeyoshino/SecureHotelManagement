namespace SecureManagement.Contracts.Rooms;
public sealed record ConfirmRoomsRequest(Guid RoomId, WriteStamp Stamp, BookingInput Data) : ReservationsRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/confirm-rooms";
}
