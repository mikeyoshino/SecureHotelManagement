namespace SecureManagement.Contracts.Rooms;
public sealed record RemoveSetupItemRequest(Guid RoomId, WriteStamp Stamp, ItemKey Data) : RoomSetupRequest, IRoomWrite
{
    public const string Route = BaseRoute + "/remove-setup-item";
}
