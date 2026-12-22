namespace SecureManagement.Contracts.Rooms;

public sealed record ListRoomsRequest : RoomRequest
{
    public const string Route = BaseRoute;
}
