namespace SecureManagement.Contracts.Rooms;
public sealed record AssignWorkerRequest(Guid RoomId, WriteStamp Stamp, WorkInput Data) : HousekeepingRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/assign-worker";
}
