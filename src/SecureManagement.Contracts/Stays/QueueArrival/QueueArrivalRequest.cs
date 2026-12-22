namespace SecureManagement.Contracts.Rooms;
public sealed record QueueArrivalRequest(Guid RoomId, WriteStamp Stamp, StayInput Data) : StaysRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/queue-arrival";
}
