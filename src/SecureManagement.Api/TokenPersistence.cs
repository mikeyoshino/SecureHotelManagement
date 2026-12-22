using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SecureManagement.Api;

public sealed class TokenDbContext(DbContextOptions<TokenDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.HasDefaultSchema("auth");
    }

    public static void Configure(DbContextOptionsBuilder builder, string connection)
    {
        builder.UseNpgsql(connection, pg => pg.MigrationsHistoryTable("__TokenMigrations", "auth"));
        builder.UseOpenIddict();
    }
}

internal sealed class TokenFactory : IDesignTimeDbContextFactory<TokenDbContext>
{
    public TokenDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TokenDbContext>();
        TokenDbContext.Configure(options, "Host=localhost;Database=hotel");
        return new TokenDbContext(options.Options);
    }
}

internal static class TokenPersistence
{
    public static void ConfigureLocalValidation(OpenIddictValidationBuilder validation) => validation.UseLocalServer();

    public static void AddTokenStore(this IServiceCollection services, string connection)
    {
        services.AddDbContext<TokenDbContext>(b => TokenDbContext.Configure(b, connection));
        services.AddOpenIddict().AddCore(o => o.UseEntityFrameworkCore().UseDbContext<TokenDbContext>());
    }
}
