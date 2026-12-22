namespace SecureManagement.Contracts.Rooms;
public abstract record StaysRequest : Common.BaseRequest
{
    protected const string BaseRoute = ApiRoute + "/stays";
}
