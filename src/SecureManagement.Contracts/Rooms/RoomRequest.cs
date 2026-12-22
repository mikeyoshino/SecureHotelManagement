using SecureManagement.Contracts.Common;

namespace SecureManagement.Contracts.Rooms;

public abstract record RoomRequest : BaseRequest
{
    protected const string BaseRoute = $"{ApiRoute}/rooms";
}
