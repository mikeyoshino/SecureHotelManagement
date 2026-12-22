namespace SecureManagement.Contracts.Rooms;
public sealed record SendToCleaningRequest(Guid RoomId, WriteStamp Stamp, WorkInput Data) : HousekeepingRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/send-to-cleaning";
}
