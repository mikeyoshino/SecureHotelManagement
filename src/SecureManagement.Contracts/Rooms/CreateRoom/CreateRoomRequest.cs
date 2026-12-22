namespace SecureManagement.Contracts.Rooms;

public sealed record CreateRoomRequest(string Number) : RoomRequest
{
    public const string Route = BaseRoute;
}
