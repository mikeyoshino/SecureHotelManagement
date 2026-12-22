using SecureManagement.Rooms.Domain;
using SecureManagement.Contracts.Rooms;
public class RoomSetupTests
{
    [Fact]
    public void Legacy_number_and_defaults()
    {
        var room = Room.Create(Guid.NewGuid(), " 001a ");
        Assert.Equal("001A", room.Number);
        Assert.False(room.Configured);
        var type = new RoomType { Rate = 1800m, Adults = 2, Children = 1 };
        room.Configure(new RoomInput { Number="001a", FloorId=Guid.NewGuid(), TypeId=Guid.NewGuid(), Rate=2000m });
        Assert.True(room.Configured);
        Assert.Equal(2000m, room.Effective(type).Rate);
        room.Rate = null;
        Assert.Equal(1800m, room.Effective(type).Rate);
    }
}
