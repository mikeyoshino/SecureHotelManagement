using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SecureManagement.Api;
using SecureManagement.Identity;
using SecureManagement.Rooms.Persistence;
using System.Threading.RateLimiting;
using SecureManagement.Infrastructure.Tenancy;
using SecureManagement.Housekeeping.Persistence;
using SecureManagement.Maintenance.Persistence;
using SecureManagement.Guests.Persistence;
using SecureManagement.Reservations.Persistence;

var initialize = args.Contains("--initialize");
var builder = WebApplication.CreateBuilder(args.Where(a => a != "--initialize").ToArray());
if (!builder.Environment.IsDevelopment())
    throw new InvalidOperationException("Only Development is configured. Supply production key management before deployment.");

var services = builder.Services;
var config = builder.Configuration;
// Local development can also be launched directly from the IDE after creating .env and .local/staff.env.
if (config.GetConnectionString("Rooms") == null || config.GetConnectionString("Identity") == null)
{
    using var local = DevelopmentDatabase.LoadSettings(config, builder.Environment.ContentRootPath);
    config["ConnectionStrings:Rooms"] = local.GetConnectionString("Rooms");
    config["ConnectionStrings:Identity"] = local.GetConnectionString("Identity");
}
string Connection(string name) => config.GetConnectionString(name)
    ?? throw new InvalidOperationException("Missing database settings. Use the local startup scripts.");

services.AddStaff(Connection("Identity"));
services.AddTokenStore(Connection("Identity"));
services.AddOpenIddict().AddServer(server =>
{
    IdentityModule.ConfigureServer(server);
    server.AddDevelopmentEncryptionCertificate().AddDevelopmentSigningCertificate();
}).AddValidation(validation =>
{
    TokenPersistence.ConfigureLocalValidation(validation);
    validation.AddAudiences(IdentityModule.Audience);
    validation.EnableTokenEntryValidation();
    validation.UseAspNetCore();
});

services.AddControllersWithViews().AddApplicationPart(typeof(IdentityModule).Assembly)
    .AddApplicationPart(typeof(RoomsDbContext).Assembly);
services.AddProblemDetails();
services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
});
services.AddSingleton(TimeProvider.System);
services.AddScoped(_ => new HotelSession(Connection("Rooms")));
services.AddDbContext<RoomsDbContext>((sp, b) => b.UseNpgsql(
    sp.GetRequiredService<HotelSession>().Connection,
    pg => pg.MigrationsHistoryTable("__EFMigrationsHistory", "rooms")));
void RegisterModule<T>(string schema) where T : DbContext
{
    services.AddDbContext<T>((sp, options) => options.UseNpgsql(sp.GetRequiredService<HotelSession>().Connection,
        pg => pg.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
    services.AddScoped<DbContext>(sp => sp.GetRequiredService<T>());
}
RegisterModule<HousekeepingDbContext>("housekeeping");
RegisterModule<MaintenanceDbContext>("maintenance");
RegisterModule<GuestsDbContext>("guests");
RegisterModule<ReservationsDbContext>("reservations");
services.AddHotelOperations(config);

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    using var setup = DevelopmentDatabase.LoadSettings(config, app.Environment.ContentRootPath);
    app.Logger.LogInformation("Applying local database migrations and development seeds");
    try
    {
        await DevelopmentDatabase.InitializeAsync(app.Services, setup);
    }
    catch (Exception ex) when (ex is Npgsql.NpgsqlException or InvalidOperationException { InnerException: Npgsql.NpgsqlException })
    {
        var databaseError = ex as Npgsql.NpgsqlException ?? (Npgsql.NpgsqlException)ex.InnerException!;
        app.Logger.LogError("Local database initialization failed ({Reason}). Check Docker Compose and the local credentials before restarting.",
            databaseError.SqlState ?? databaseError.GetType().Name);
        Environment.ExitCode = 1;
        return;
    }
    if (initialize) return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
await app.RunAsync();
