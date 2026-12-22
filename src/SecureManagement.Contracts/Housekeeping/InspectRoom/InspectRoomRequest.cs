namespace SecureManagement.Contracts.Rooms;
public sealed record InspectRoomRequest(Guid RoomId, WriteStamp Stamp, WorkInput Data) : HousekeepingRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/inspect-room";
}
