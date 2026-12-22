namespace SecureManagement.Contracts.Rooms;
public sealed record FinishCleaningRequest(Guid RoomId, WriteStamp Stamp, WorkInput Data) : HousekeepingRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/finish-cleaning";
}
