namespace SecureManagement.Contracts.Rooms;
public sealed record SaveRoomRequest(Guid RoomId, WriteStamp Stamp, RoomInput Data) : RoomSetupRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/save-room";
}
