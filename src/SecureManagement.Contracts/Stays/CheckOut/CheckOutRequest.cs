namespace SecureManagement.Contracts.Rooms;
public sealed record CheckOutRequest(Guid RoomId, WriteStamp Stamp, StayInput Data) : StaysRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/check-out";
}
