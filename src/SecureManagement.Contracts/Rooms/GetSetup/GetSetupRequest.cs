namespace SecureManagement.Contracts.Rooms;
public sealed record GetSetupRequest() : RoomRequest
{
    public const string Route = BaseRoute + "/setup";
}
