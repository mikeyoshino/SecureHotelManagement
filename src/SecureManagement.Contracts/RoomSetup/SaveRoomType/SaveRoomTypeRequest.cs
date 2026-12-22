namespace SecureManagement.Contracts.Rooms;
public sealed record SaveRoomTypeRequest(Guid RoomId, WriteStamp Stamp, SetupItem Data) : RoomSetupRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/save-room-type";
}
