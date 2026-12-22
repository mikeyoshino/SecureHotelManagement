using FluentValidation;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Rooms.Features;
using Microsoft.AspNetCore.Authorization;
using OpenIddict.Abstractions;
using OpenIddict.Validation.AspNetCore;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Identity;
using SecureManagement.Infrastructure.Behaviors;
using SecureManagement.Infrastructure.Tenancy;
using SecureManagement.Rooms;
using SecureManagement.Rooms.Persistence;
using SecureManagement.SharedKernel.Authorization;
using SecureManagement.SharedKernel.Tenancy;
using System.Security.Claims;

namespace SecureManagement.Api;

internal static class HotelOperations
{
    public static void AddHotelOperations(this IServiceCollection services, IConfiguration config)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<HotelAccess>();
        services.AddScoped<IHotelAccess>(sp => sp.GetRequiredService<HotelAccess>());
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<HotelAccess>());
        services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        services.AddAuthorization(options =>
        {
            foreach (var permission in StaffPermissions.Policies)
                options.AddPolicy(permission, policy => policy
                    .AddAuthenticationSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)
                    .RequireAuthenticatedUser().AddRequirements(new Permission(permission)));
        });
        services.AddScoped<StaffDirectory>();
        services.AddRooms();
        services.AddScoped<RoomScope>();
        services.AddScoped<IRoomScope>(sp => sp.GetRequiredService<RoomScope>());
        services.AddScoped<HotelData>();
        services.AddScoped<RoomWriter>();
        services.AddScoped<SetupService>();
        services.AddScoped<RoomOperations>();
        services.AddScoped<FrontDesk>();
        services.AddScoped<BoardReader>();
        services.AddValidatorsFromAssemblyContaining<HotelAccess>();
        services.AddScoped<IHotelTransaction, TenantTransaction<RoomsDbContext>>();
        services.AddMediatR(options =>
        {
            options.RegisterServicesFromAssembly(typeof(RoomsModule).Assembly);
            options.RegisterServicesFromAssembly(typeof(HotelAccess).Assembly);
            options.AddOpenBehavior(typeof(HotelBehavior<,>));
            if (config["MediatR:LicenseKey"] is { Length: > 0 } key) options.LicenseKey = key;
        });
        services.AddExceptionHandler<ApiErrors>();
    }
}

internal sealed record Permission(string Name) : IAuthorizationRequirement;

internal sealed class PermissionHandler(IHotelAccess access, IHttpContextAccessor http)
    : AuthorizationHandler<Permission>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, Permission requirement)
    {
        if (await access.AllowedAsync(requirement.Name, http.HttpContext!.RequestAborted))
            context.Succeed(requirement);
    }
}

internal sealed class HotelAccess(IHttpContextAccessor http, IMembershipReader memberships, ILogger<HotelAccess> log)
    : IHotelAccess, ITenantContext
{
    private ClaimsPrincipal? Principal => http.HttpContext?.User;
    public Guid UserId => Guid.TryParse(Principal?.GetClaim(OpenIddictConstants.Claims.Subject), out var id) ? id : Guid.Empty;
    public Guid TenantId => Guid.TryParse(Principal?.GetClaim("hotel"), out var id) ? id : Guid.Empty;

    public async Task<bool> AllowedAsync(string permission, CancellationToken ct)
    {
        if (Principal?.Identity?.IsAuthenticated == true && Principal.HasScope(IdentityModule.Audience)
            && UserId != Guid.Empty && TenantId != Guid.Empty)
        {
            var active = await memberships.FindActiveAsync(UserId, ct);
            if (active?.TenantId == TenantId && StaffPermissions.Allows(active.Permissions, permission)) return true;
        }
        log.LogWarning("Denied {Permission} for {Subject} at {Hotel}", permission, UserId, TenantId);
        return false;
    }
}
