using SecureManagement.Contracts.Rooms;

public class RoleAccessTests
{
    [Fact]
    public void Only_authorized_roles_see_guests_and_worker_is_scoped()
    {
        Assert.Equal([HotelRole.Manager, HotelRole.FrontDesk], Enum.GetValues<HotelRole>()
            .Where(r => StaffPermissions.For(r).Contains(StaffPermissions.Guests)).ToArray());
        Assert.DoesNotContain("Rooms.View", StaffPermissions.For(HotelRole.Housekeeper));
        Assert.Equal("Rooms.View", Assert.Single(StaffPermissions.For(HotelRole.Viewer)));
        Assert.Empty(StaffPermissions.For((HotelRole)99));
    }
}
