using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;

namespace SecureManagement.Web.Authentication;

[Route("session")]
public sealed class StaffSessionController(SessionStore sessions, IHttpClientFactory factory,
    IConfiguration config, ILogger<StaffSessionController> log) : Controller
{
    public const string Authority = "https://localhost:7241/";
    public const string ClientId = "securemanagement-web";

    [HttpGet("login"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Login()
    {
        try
        {
            // The OIDC handler loads discovery metadata while executing the challenge.
            await HttpContext.ChallengeAsync(OpenIdConnectDefaults.AuthenticationScheme,
                new AuthenticationProperties { RedirectUri = "/" });
            return new EmptyResult();
        }
        catch (InvalidOperationException ex) when (ex.InnerException is IOException or HttpRequestException
            && !HttpContext.RequestAborted.IsCancellationRequested && !Response.HasStarted)
        {
            log.LogWarning("Cannot load sign-in metadata from {Authority}. Check the local API, PostgreSQL and HTTPS trust.", Authority);
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return View("Unavailable");
        }
    }

    [HttpPost("logout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var token = await sessions.AccessTokenAsync(User);
        if (token is not null)
        {
            try
            {
                using var api = factory.CreateClient("hotel");
                api.Timeout = TimeSpan.FromSeconds(5);
                using var response = await api.PostAsync("connect/revoke",
                    new FormUrlEncodedContent(new Dictionary<string, string>
                    {
                        ["token"] = token, ["client_id"] = ClientId, ["client_secret"] = config["Oidc:ClientSecret"]!
                    }));
                response.EnsureSuccessStatusCode();
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
            {
                log.LogWarning("Remote revocation unavailable. Removing local session.");
            }
        }
        return SignOut(new AuthenticationProperties { RedirectUri = "/" },
            OpenIdConnectDefaults.AuthenticationScheme, CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
