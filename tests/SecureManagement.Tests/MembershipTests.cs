using Microsoft.EntityFrameworkCore;
using SecureManagement.Identity;
using SecureManagement.Identity.Persistence;

public class MembershipTests
{
    [Fact]
    public async Task Permissions_are_reloaded_and_ambiguous_active_hotels_are_rejected()
    {
        var options = new DbContextOptionsBuilder<StaffDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new StaffDbContext(options);
        var reader = new MembershipReader(db);
        var id = Guid.NewGuid();
        var first = new Membership { UserId = id, TenantId = Guid.NewGuid(), Role = SecureManagement.Contracts.Rooms.HotelRole.Manager, Active = true };
        var second = new Membership { UserId = id, TenantId = Guid.NewGuid(), Active = false };
        db.AddRange(first, second);
        await db.SaveChangesAsync();
        Assert.Contains("Rooms.Create", (await reader.FindActiveAsync(id, default))!.Permissions);
        second.Active = true;
        await db.SaveChangesAsync();
        Assert.Null(await reader.FindActiveAsync(id, default));
        first.Active = false;
        await db.SaveChangesAsync();
        var active = await reader.FindActiveAsync(id, default);
        Assert.Equal(second.TenantId, active!.TenantId);
        Assert.Equal("Rooms.View", Assert.Single(active.Permissions));
        second.Active = false;
        await db.SaveChangesAsync();
        Assert.Null(await reader.FindActiveAsync(id, default));
    }
}
