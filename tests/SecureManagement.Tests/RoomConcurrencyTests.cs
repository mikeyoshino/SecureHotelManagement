using SecureManagement.Rooms.Domain;
using SecureManagement.SharedKernel.Tenancy;
public class RoomConcurrencyTests
{
    [Fact]
    public void Stale_write_cannot_advance_version()
    {
        var room = Room.Create(Guid.NewGuid(), "101");
        room.Advance(0);
        Assert.Throws<OperationFailure>(() => room.Advance(0));
        Assert.Equal(1, room.Version);
    }
}
