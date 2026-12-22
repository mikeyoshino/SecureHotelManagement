namespace SecureManagement.Contracts.Rooms;
public sealed record SavePolicyRequest(Guid RoomId, WriteStamp Stamp, PolicyInput Data) : RoomSetupRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/save-policy";
}
