namespace SecureManagement.Contracts.Rooms;
public sealed record GetBoardRoomRequest(Guid Id) : RoomRequest
{
    public const string Route = BaseRoute + "/{id:guid}/board";
    public static string BuildRoute(Guid id) => Route.Replace("{id:guid}",id.ToString("D"));
}
