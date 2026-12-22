using Microsoft.EntityFrameworkCore;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Rooms.Domain;
using SecureManagement.Rooms.Persistence;
using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Api;

internal static class DevelopmentRoomSeed
{
    private sealed record SeedActor(Guid TenantId, Guid UserId) : ITenantContext;

    public static async Task RunAsync(string runtimeConnection)
    {
        var actor = new SeedActor(Identity.DevelopmentSeed.OrchidId, Guid.Empty);
        var options = new DbContextOptionsBuilder<RoomsDbContext>();
        RoomsDbContext.Configure(options, runtimeConnection);
        await using var db = new RoomsDbContext(options.Options, actor);
        await using var tx = await db.Database.BeginTransactionAsync();
        var hotel = actor.TenantId;
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT set_config('app.tenant_id',{hotel.ToString("D")},true)");
        await PopulateAsync(db);
        await tx.CommitAsync();
    }

    internal static async Task PopulateAsync(RoomsDbContext db)
    {
        var hotel = Identity.DevelopmentSeed.OrchidId;
        if (await db.Rooms.AnyAsync() || await db.Set<Building>().AnyAsync() || await db.Set<RoomType>().AnyAsync() ||
            await db.Set<Amenity>().AnyAsync() || await db.Set<HotelSettings>().AnyAsync()) return;
        var building = new Building { TenantId = hotel, Name = "อาคาร A" };
        var type = new RoomType { TenantId = hotel, Name = "Deluxe King", Adults = 2, Children = 1, Rate = 1800m, Beds = "King" };
        db.AddRange(building, type);
        for (var index = 1; index <= 2; index++)
        {
            var floor = new Floor { TenantId = hotel, Name = $"ชั้น {index}", BuildingId = building.Id, Order = index };
            db.Add(floor);
            for (var n = 1; n <= 6; n++)
            {
                var room = Room.Create(hotel, $"{index}{n:D2}");
                room.Configure(new RoomInput { Number = room.Number, FloorId = floor.Id, TypeId = type.Id });
                db.Add(room);
            }
        }
        await db.SaveChangesAsync();
    }
}
