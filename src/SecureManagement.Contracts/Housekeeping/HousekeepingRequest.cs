namespace SecureManagement.Contracts.Rooms;
public abstract record HousekeepingRequest : Common.BaseRequest
{
    protected const string BaseRoute = ApiRoute + "/housekeeping";
}
