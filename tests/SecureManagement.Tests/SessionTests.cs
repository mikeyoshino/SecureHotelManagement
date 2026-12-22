using Microsoft.AspNetCore.Authentication;
using SecureManagement.Web.Authentication;
using System.Security.Claims;

public class SessionTests
{
    [Fact]
    public async Task Existing_circuit_cannot_use_ticket_after_logout_or_timeout()
    {
        var store = new SessionStore(TimeProvider.System);
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub","one")], "test"));
        var props = new AuthenticationProperties { ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(1) };
        props.StoreTokens([new AuthenticationToken { Name = "access_token", Value = "one-token" }]);
        var key = await store.StoreAsync(new AuthenticationTicket(principal, props, "test"));
        Assert.Equal("one-token", await store.AccessTokenAsync(principal));
        await store.RemoveAsync(key);
        Assert.Null(await store.AccessTokenAsync(principal));
        props.ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(-1);
        var expired = await store.StoreAsync(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity("test")), props, "test"));
        Assert.Null(await store.RetrieveAsync(expired));
    }
}
