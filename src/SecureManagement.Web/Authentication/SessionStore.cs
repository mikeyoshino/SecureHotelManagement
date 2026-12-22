using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Caching.Memory;

namespace SecureManagement.Web.Authentication;

// Only an opaque session key travels in the protected browser cookie.
public sealed class SessionStore(TimeProvider clock) : ITicketStore, IDisposable
{
    private const string SessionClaim = "sm_session";
    private readonly MemoryCache tickets = new(new MemoryCacheOptions());

    public Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var key = Guid.NewGuid().ToString("N");
        var identity = (ClaimsIdentity)ticket.Principal.Identity!;
        foreach (var claim in identity.FindAll(SessionClaim).ToArray()) identity.RemoveClaim(claim);
        identity.AddClaim(new Claim(SessionClaim, key));
        var expiry = ticket.Properties.ExpiresUtc ?? clock.GetUtcNow().AddMinutes(15);
        ticket.Properties.ExpiresUtc = expiry;
        tickets.Set(key, ticket, expiry);
        return Task.FromResult(key);
    }

    public Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        // Session lifetime is fixed. A late renewal must never recreate a removed ticket.
        return Task.CompletedTask;
    }

    public Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        var ticket = tickets.Get<AuthenticationTicket>(key);
        if (ticket?.Properties.ExpiresUtc <= clock.GetUtcNow())
        {
            tickets.Remove(key);
            ticket = null;
        }
        return Task.FromResult(ticket);
    }

    public async Task<string?> AccessTokenAsync(ClaimsPrincipal user)
    {
        var key = user.FindFirstValue(SessionClaim);
        if (key is null) return null;
        var ticket = await RetrieveAsync(key);
        if (ticket is null || ticket.Principal.FindFirstValue("sub") != user.FindFirstValue("sub")) return null;
        return ticket.Properties.GetTokenValue("access_token");
    }

    public Task RemoveAsync(string key)
    {
        tickets.Remove(key);
        return Task.CompletedTask;
    }

    public void Dispose() => tickets.Dispose();
}
