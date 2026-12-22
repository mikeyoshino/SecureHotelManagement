namespace SecureManagement.Contracts.Rooms;
public sealed record SaveFloorRequest(Guid RoomId, WriteStamp Stamp, SetupItem Data) : RoomSetupRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/save-floor";
}
