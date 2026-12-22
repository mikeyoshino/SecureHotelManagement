namespace SecureManagement.Contracts.Rooms;
public sealed record ChangeDepartureRequest(Guid RoomId, WriteStamp Stamp, StayInput Data) : StaysRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/change-departure";
}
