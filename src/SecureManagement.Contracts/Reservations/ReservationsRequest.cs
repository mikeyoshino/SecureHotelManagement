namespace SecureManagement.Contracts.Rooms;
public abstract record ReservationsRequest : Common.BaseRequest
{
    protected const string BaseRoute = ApiRoute + "/reservations";
}
