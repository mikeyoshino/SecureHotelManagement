using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;
using SecureManagement.Identity.Persistence;
using SecureManagement.SharedKernel.Authorization;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace SecureManagement.Identity;

public static class IdentityModule
{
    public const string ClientId = "securemanagement-web";
    public const string Audience = "hotel-api";
    public const string Issuer = "https://localhost:7241/";
    public const string Web = "https://localhost:7242/";

    public static void AddStaff(this IServiceCollection services, string connection)
    {
        services.AddDbContext<StaffDbContext>(b => StaffDbContext.Configure(b, connection));
        services.AddScoped<IMembershipReader, MembershipReader>();
        services.AddIdentity<Staff, IdentityRole<Guid>>(options =>
        {
            options.Password.RequiredLength = 14;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        }).AddEntityFrameworkStores<StaffDbContext>().AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(o =>
        {
            o.Cookie.Name = "__Host-sm-identity";
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            o.Cookie.HttpOnly = true;
            o.Cookie.SameSite = SameSiteMode.Lax;
            o.LoginPath = "/account/login";
            o.SlidingExpiration = false;
            o.ExpireTimeSpan = TimeSpan.FromMinutes(15);
        });
    }

    public static void ConfigureServer(OpenIddictServerBuilder server)
    {
        server.SetIssuer(new Uri(Issuer))
            .SetAuthorizationEndpointUris("connect/authorize")
            .SetTokenEndpointUris("connect/token")
            .SetRevocationEndpointUris("connect/revoke")
            .SetEndSessionEndpointUris("connect/logout")
            .AllowAuthorizationCodeFlow().RequireProofKeyForCodeExchange()
            .RegisterScopes(Audience)
            .SetAccessTokenLifetime(TimeSpan.FromMinutes(15));
        server.UseAspNetCore().EnableAuthorizationEndpointPassthrough()
            .EnableTokenEndpointPassthrough().EnableEndSessionEndpointPassthrough();
    }

    public static async Task RegisterClientAsync(IOpenIddictApplicationManager manager, string secret)
    {
        var client = new OpenIddictApplicationDescriptor
        {
            ClientId = ClientId,
            ClientType = ClientTypes.Confidential,
            ClientSecret = secret,
            ConsentType = ConsentTypes.Implicit,
            RedirectUris = { new Uri(Web + "signin-oidc") },
            PostLogoutRedirectUris = { new Uri(Web + "signout-callback-oidc") },
            Permissions =
            {
                Permissions.Endpoints.Authorization, Permissions.Endpoints.Token,
                Permissions.Endpoints.Revocation, Permissions.Endpoints.EndSession,
                Permissions.GrantTypes.AuthorizationCode, Permissions.ResponseTypes.Code,
                Permissions.Prefixes.Scope + Audience
            }
        };
        var registered = await manager.FindByClientIdAsync(ClientId);
        if (registered is null) await manager.CreateAsync(client);
        else await manager.UpdateAsync(registered, client);
    }
}
