namespace SecureManagement.Contracts.Rooms;
public sealed record CompleteRepairRequest(Guid RoomId, WriteStamp Stamp, RepairInput Data) : RepairsRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/complete-repair";
}
