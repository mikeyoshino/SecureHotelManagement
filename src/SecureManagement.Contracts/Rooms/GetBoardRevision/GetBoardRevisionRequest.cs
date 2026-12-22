namespace SecureManagement.Contracts.Rooms;
public sealed record GetBoardRevisionRequest() : RoomRequest
{
    public const string Route = BaseRoute + "/board/revision";
}
