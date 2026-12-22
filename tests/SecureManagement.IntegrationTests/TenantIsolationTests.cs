using Npgsql;
using Microsoft.EntityFrameworkCore;
using SecureManagement.Rooms.Persistence;
using SecureManagement.SharedKernel.Tenancy;
using SecureManagement.Infrastructure.Tenancy;
using SecureManagement.Rooms.Domain;

public sealed class DatabaseFact : FactAttribute
{
    public DatabaseFact()
    {
        if (Environment.GetEnvironmentVariable("SM_INTEGRATION") != "1")
            Skip = "Run scripts/Test-Local.ps1 for isolated PostgreSQL tests";
    }

    public static string Connection(string key)
    {
        var builder = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ConnectionStrings__" + key));
        if (builder.Database != "hotel_test") throw new InvalidOperationException("Requires hotel_test");
        builder.MaxPoolSize = 1;
        return builder.ConnectionString;
    }
}

public class TenantIsolationTests
{
    private sealed record Context(Guid TenantId, Guid UserId) : ITenantContext;

    [DatabaseFact]
    public async Task Runtime_role_cannot_escape_scope_even_without_EF_filters()
    {
        var options = new DbContextOptionsBuilder<RoomsDbContext>().UseNpgsql(DatabaseFact.Connection("Rooms")).Options;
        var a = new Context(Guid.NewGuid(), Guid.NewGuid());
        var b = a with { TenantId = Guid.NewGuid() };
        await using var db = new RoomsDbContext(options, a);
        var tx = new TenantTransaction<RoomsDbContext>(db, a);
        var room = Room.Create(a.TenantId, "101");
        await tx.RunAsync(() => { db.Rooms.Add(room); return Task.FromResult(true); }, default);
        Assert.Empty(await db.Rooms.IgnoreQueryFilters().ToListAsync());
        await using var other = new RoomsDbContext(options, b);
        var foreign = new TenantTransaction<RoomsDbContext>(other, b);
        var ex = await Assert.ThrowsAsync<PostgresException>(() => foreign.RunAsync(async () =>
        {
            Assert.Empty(await other.Rooms.IgnoreQueryFilters().ToListAsync());
            return await other.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO rooms.room (id, tenant_id, number) VALUES ({Guid.NewGuid()}, {a.TenantId}, '202')");
        }, default));
        Assert.Equal("42501", ex.SqlState);
        Assert.Empty(await other.Rooms.IgnoreQueryFilters().ToListAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => tx.RunAsync<bool>(async () =>
        {
            db.Rooms.Add(Room.Create(a.TenantId, "303"));
            await db.SaveChangesAsync();
            throw new InvalidOperationException("Rollback probe");
        }, default));
        Assert.Empty(await db.Rooms.IgnoreQueryFilters().ToListAsync());
        var updated = await foreign.RunAsync(() =>
            other.Database.ExecuteSqlInterpolatedAsync($"UPDATE rooms.room SET number='404' WHERE id={room.Id}"), default);
        Assert.Equal(0, updated);
        var auditUpdate = await Assert.ThrowsAsync<PostgresException>(() => tx.RunAsync(() =>
            db.Database.ExecuteSqlRawAsync("UPDATE rooms.transition SET \"Action\"='changed'"), default));
        Assert.Equal("42501", auditUpdate.SqlState);
        await tx.RunAsync(async () =>
        {
            Assert.Equal(room.Id, (await db.Rooms.AsNoTracking().SingleAsync()).Id);
            return true;
        }, default);
        Assert.False(await db.Database.SqlQueryRaw<bool>("""
            SELECT rolsuper OR rolbypassrls OR has_table_privilege('rooms.room','TRUNCATE') AS "Value"
            FROM pg_roles WHERE rolname=current_user
            """).SingleAsync());
    }
}
