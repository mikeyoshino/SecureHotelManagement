using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using SecureManagement.Web.Authentication;
using SecureManagement.Web.Components;
using SecureManagement.Web.Features.Rooms;

var builder = WebApplication.CreateBuilder(args);
if (!builder.Environment.IsDevelopment())
    throw new InvalidOperationException("Configure production sessions, issuer and HTTPS before deployment.");

var services = builder.Services;
builder.Logging.ClearProviders().AddConsole();
// Use the developer's ASP.NET Core key ring across restarts. SessionStore remains process-local.
services.AddDataProtection().SetApplicationName("SecureManagement.Web.Development");
services.AddAntiforgery(options =>
{
    // Browsers share localhost cookies across ports. Keep this separate from the Identity host.
    options.Cookie.Name = "__Host-sm-web-antiforgery";
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});
services.AddRazorComponents().AddInteractiveServerComponents();
services.AddCascadingAuthenticationState();
services.AddControllersWithViews();
services.AddAuthorization();
services.AddSingleton(TimeProvider.System);
services.AddSingleton<SessionStore>();
services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.Cookie.Name = "__Host-sm-web";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(15);
    options.SlidingExpiration = false;
})
.AddOpenIdConnect(options =>
{
    options.Authority = StaffSessionController.Authority;
    options.ClientId = StaffSessionController.ClientId;
    options.ClientSecret = builder.Configuration["Oidc:ClientSecret"]
        ?? throw new InvalidOperationException("Start Web with the local client secret.");
    options.ResponseType = "code";
    options.UsePkce = true;
    options.MapInboundClaims = false;
    options.SaveTokens = true;
    options.Scope.Clear();
    options.Scope.Add("openid");
    options.Scope.Add("hotel-api");
    options.SignedOutRedirectUri = "/";
    options.ResponseMode = "query";
    options.AuthenticationMethod = OpenIdConnectRedirectBehavior.RedirectGet;
});
services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
    .Configure<SessionStore>((options, sessions) => options.SessionStore = sessions);
services.AddHttpClient("hotel", c => c.BaseAddress = new Uri(StaffSessionController.Authority))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false });
services.AddScoped<SessionTokenHandler>();
services.AddScoped<RoomsApiClient>();

var app = builder.Build();
app.UseExceptionHandler(error => error.Run(async context =>
{
    context.Response.StatusCode = 500;
    await context.Response.WriteAsync("Request failed. Return to the home page and try again.");
}));
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapControllers();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
