namespace SecureManagement.Contracts.Rooms;
public sealed record ReassignRoomRequest(Guid RoomId, WriteStamp Stamp, BookingInput Data) : ReservationsRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/reassign-room";
}
