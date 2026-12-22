namespace SecureManagement.Contracts.Rooms;
public sealed record CheckInRequest(Guid RoomId, WriteStamp Stamp, StayInput Data) : StaysRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/check-in";
}
