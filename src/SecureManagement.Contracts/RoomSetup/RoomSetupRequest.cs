namespace SecureManagement.Contracts.Rooms;
public abstract record RoomSetupRequest : Common.BaseRequest
{
    protected const string BaseRoute = ApiRoute + "/room-setup";
}
