using System.Net;
using Microsoft.EntityFrameworkCore;
using SecureManagement.Identity.Persistence;
using SecureManagement.Identity;

public class IdentityTests
{
    [DatabaseFact]
    public async Task Exactly_one_active_membership_is_required()
    {
        var options = new DbContextOptionsBuilder<StaffDbContext>().UseNpgsql(DatabaseFact.Connection("Identity")).Options;
        await using var db = new StaffDbContext(options);
        await using var rollback = await db.Database.BeginTransactionAsync();
        var reader = new MembershipReader(db);
        Assert.Null(await reader.FindActiveAsync(Guid.NewGuid(), default));
        var user = await db.Users.SingleAsync(x => x.UserName == "Viewer");
        var first = await reader.FindActiveAsync(user.Id, default);
        Assert.NotNull(first);
        Assert.DoesNotContain("Rooms.Create", first.Permissions);
        var second = await db.Hotels.FirstAsync(h => h.Id != first.TenantId);
        db.Memberships.Add(new Membership { UserId = user.Id, TenantId = second.Id, Active = true });
        await db.SaveChangesAsync();
        Assert.Null(await reader.FindActiveAsync(user.Id, default));
    }

    [DatabaseFact]
    public async Task Reject_unknown_redirect_and_missing_PKCE()
    {
        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });
        var url = "https://localhost:7241/connect/authorize?client_id=securemanagement-web&response_type=code&scope=openid&redirect_uri=";
        using var foreign = await http.GetAsync(url + "https://example.invalid/callback");
        Assert.Equal(HttpStatusCode.BadRequest, foreign.StatusCode);
        using var noProof = await http.GetAsync(url + "https://localhost:7242/signin-oidc");
        Assert.True(noProof.StatusCode == HttpStatusCode.BadRequest ||
            noProof.Headers.Location?.Query.Contains("error=invalid_request") == true);
    }
}
