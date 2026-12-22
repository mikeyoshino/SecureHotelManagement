namespace SecureManagement.Contracts.Rooms;
public sealed record StartCleaningRequest(Guid RoomId, WriteStamp Stamp, WorkInput Data) : HousekeepingRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/start-cleaning";
}
