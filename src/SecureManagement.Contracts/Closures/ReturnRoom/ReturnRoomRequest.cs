namespace SecureManagement.Contracts.Rooms;
public sealed record ReturnRoomRequest(Guid RoomId, WriteStamp Stamp, RepairInput Data) : ClosuresRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/return-room";
}
