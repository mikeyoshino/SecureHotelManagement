namespace SecureManagement.Contracts.Rooms;

public sealed record GetRoomRequest : RoomRequest
{
    public const string Route = BaseRoute + "/{id:guid}";

    public static string BuildRoute(Guid id) => Route.Replace("{id:guid}", id.ToString("D"));
}
