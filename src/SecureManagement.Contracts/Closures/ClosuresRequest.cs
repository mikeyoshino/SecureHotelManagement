namespace SecureManagement.Contracts.Rooms;
public abstract record ClosuresRequest : Common.BaseRequest
{
    protected const string BaseRoute = ApiRoute + "/closures";
}
