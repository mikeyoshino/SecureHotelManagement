namespace SecureManagement.Contracts.Rooms;
public sealed record SaveBuildingRequest(Guid RoomId, WriteStamp Stamp, SetupItem Data) : RoomSetupRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/save-building";
}
