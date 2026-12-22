using SecureManagement.Contracts.Rooms;

public class RouteTests
{
    [Fact]
    public void Request_urls_match_the_public_room_resource()
    {
        var id = Guid.NewGuid();
        Assert.Equal("api/rooms", CreateRoomRequest.Route);
        Assert.Equal("api/rooms", ListRoomsRequest.Route);
        Assert.Equal($"api/rooms/{id:D}", GetRoomRequest.BuildRoute(id));
        Assert.Equal("api/rooms/{id:guid}", GetRoomRequest.Route);
    }
}
