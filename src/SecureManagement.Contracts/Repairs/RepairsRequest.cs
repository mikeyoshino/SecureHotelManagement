namespace SecureManagement.Contracts.Rooms;
public abstract record RepairsRequest : Common.BaseRequest
{
    protected const string BaseRoute = ApiRoute + "/repairs";
}
