namespace SecureManagement.Contracts.Rooms;
public sealed record RetireRoomRequest(Guid RoomId, WriteStamp Stamp, ItemKey Data) : RoomSetupRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/retire-room";
}
