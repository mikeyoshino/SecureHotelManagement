namespace SecureManagement.Contracts.Rooms;
public sealed record ReportRepairRequest(Guid RoomId, WriteStamp Stamp, RepairInput Data) : RepairsRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/report-repair";
}
