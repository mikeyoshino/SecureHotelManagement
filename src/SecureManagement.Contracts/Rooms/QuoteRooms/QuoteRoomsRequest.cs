namespace SecureManagement.Contracts.Rooms;
public sealed record QuoteRoomsRequest(Guid RoomId, BookingInput Data) : RoomRequest
{
    public const string Route = BaseRoute + "/quote";
}
