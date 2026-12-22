namespace SecureManagement.Contracts.Rooms;
public sealed record MoveGuestRequest(Guid RoomId, WriteStamp Stamp, StayInput Data) : StaysRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/move-guest";
}
