namespace SecureManagement.Contracts.Rooms;
public sealed record CloseRoomRequest(Guid RoomId, WriteStamp Stamp, RepairInput Data) : ClosuresRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/close-room";
}
