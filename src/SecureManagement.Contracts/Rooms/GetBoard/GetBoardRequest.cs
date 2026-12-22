namespace SecureManagement.Contracts.Rooms;
public sealed record GetBoardRequest(BoardFilter Filter) : RoomRequest
{
    public const string Route = BaseRoute + "/board";
}
