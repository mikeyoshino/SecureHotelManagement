namespace SecureManagement.Contracts.Rooms;
public sealed record SetDndRequest(Guid RoomId, WriteStamp Stamp, StayInput Data) : StaysRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/set-dnd";
}
