using System.Security.Claims;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using SecureManagement.Identity.Persistence;
using SecureManagement.SharedKernel.Authorization;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace SecureManagement.Identity.Controllers;

public sealed class AuthorizationController(SignInManager<Staff> login, IMembershipReader memberships) : Controller
{
    private const string Server = OpenIddictServerAspNetCoreDefaults.AuthenticationScheme;

    [Authorize(AuthenticationSchemes = "Identity.Application")]
    [HttpGet("~/connect/authorize")]
    public async Task<IActionResult> AuthorizeClient(CancellationToken ct)
    {
        var request = HttpContext.GetOpenIddictServerRequest()!;
        var user = await login.UserManager.GetUserAsync(User);
        if (user is null || request.ClientId != IdentityModule.ClientId ||
            !request.HasScope(IdentityModule.Audience)) return StatusCode(403);
        var membership = await memberships.FindActiveAsync(user.Id, ct);
        if (membership is null) return StatusCode(403);

        var identity = new ClaimsIdentity(Server, Claims.Name, Claims.Role);
        identity.SetClaim(Claims.Subject, user.Id.ToString());
        identity.SetClaim("hotel", membership.TenantId.ToString());
        foreach (var permission in membership.Permissions) identity.AddClaim(new Claim("permission", permission));
        identity.SetDestinations(c => c.Type switch
        {
            Claims.Subject or "permission" => [Destinations.AccessToken, Destinations.IdentityToken],
            _ => [Destinations.AccessToken]
        });
        var principal = new ClaimsPrincipal(identity);
        principal.SetScopes(request.GetScopes());
        principal.SetResources(IdentityModule.Audience);
        return SignIn(principal, Server);
    }

    [HttpPost("~/connect/token")]
    public async Task<IActionResult> Exchange(CancellationToken ct)
    {
        var result = await HttpContext.AuthenticateAsync(Server);
        if (result.Principal is not { } p || !Guid.TryParse(p.GetClaim(Claims.Subject), out var id))
            return Forbid(Server);
        var membership = await memberships.FindActiveAsync(id, ct);
        if (membership is null || p.GetClaim("hotel") != membership.TenantId.ToString()) return Forbid(Server);
        return SignIn(p, Server);
    }

    [HttpGet("~/connect/logout")]
    public IActionResult Logout() => View();

    [HttpPost("~/connect/logout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EndSession()
    {
        await login.SignOutAsync();
        return SignOut(new AuthenticationProperties(), Server);
    }
}
