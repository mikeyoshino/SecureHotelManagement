namespace SecureManagement.Contracts.Rooms;
public sealed record EditReservationRequest(Guid RoomId, WriteStamp Stamp, BookingInput Data) : ReservationsRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/edit-reservation";
}
