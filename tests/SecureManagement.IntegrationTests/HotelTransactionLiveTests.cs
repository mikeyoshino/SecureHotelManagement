using Microsoft.EntityFrameworkCore;
using Npgsql;
using SecureManagement.Housekeeping.Domain;
using SecureManagement.Housekeeping.Persistence;
using SecureManagement.Infrastructure.Tenancy;
using SecureManagement.Rooms.Domain;
using SecureManagement.Rooms.Persistence;
using SecureManagement.SharedKernel.Tenancy;

public class HotelTransactionLiveTests
{
    private sealed record Context(Guid TenantId, Guid UserId) : ITenantContext;

    [DatabaseFact]
    public async Task Failure_after_both_saves_rolls_back_room_cleaning_and_audit()
    {
        var actor = new Context(Guid.NewGuid(), Guid.NewGuid());
        await using var session = new HotelSession(DatabaseFact.Connection("Rooms"));
        await using var rooms = new RoomsDbContext(new DbContextOptionsBuilder<RoomsDbContext>()
            .UseNpgsql(session.Connection).Options, actor);
        await using var cleaning = new HousekeepingDbContext(new DbContextOptionsBuilder<HousekeepingDbContext>()
            .UseNpgsql(session.Connection).Options, actor);
        var tx = new TenantTransaction<RoomsDbContext>(rooms, actor, [cleaning]);
        var room = Room.Create(actor.TenantId, "100");
        await Assert.ThrowsAsync<InvalidOperationException>(() => tx.RunAsync<bool>(async () =>
        {
            rooms.Add(room);
            rooms.Audit(actor.UserId, "RoomTest", room.Id, "rollback");
            await rooms.SaveChangesAsync();
            cleaning.Add(new CleaningJob { TenantId = actor.TenantId, RoomId = room.Id, Created = DateTimeOffset.UtcNow });
            await cleaning.SaveChangesAsync();
            Assert.Single(await rooms.Rooms.ToListAsync());
            Assert.Single(await cleaning.Set<CleaningJob>().ToListAsync());
            throw new InvalidOperationException("Rollback probe");
        }, default));
        await tx.RunAsync(async () =>
        {
            Assert.Empty(await rooms.Rooms.ToListAsync());
            Assert.Empty(await cleaning.Set<CleaningJob>().ToListAsync());
            return true;
        }, default);
        await using var observer = new NpgsqlConnection(DatabaseFact.Connection("AuditTest"));
        await observer.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT count(*) FROM rooms.audit WHERE \"Resource\" = @id", observer);
        command.Parameters.AddWithValue("id", room.Id);
        Assert.Equal(0L, await command.ExecuteScalarAsync());
    }
}
