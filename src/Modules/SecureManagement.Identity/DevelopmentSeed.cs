using Microsoft.AspNetCore.Identity;
using SecureManagement.Contracts.Rooms;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SecureManagement.Identity.Persistence;

namespace SecureManagement.Identity;

public static class DevelopmentSeed
{
    private static readonly Hotel Orchid = new(Guid.Parse("22f7cb85-c2a5-47a3-8044-f0085bd6ab31"), "Orchid Hotel");
    private static readonly Hotel Harbour = new(Guid.Parse("9c3278f0-9f24-4ecb-b48d-bc12ef1c58f9"), "The Harbour");
    private static readonly (string Name, Hotel Hotel, HotelRole Role)[] Accounts =
    [
        ("ManagerA", Orchid, HotelRole.Manager), ("ManagerB", Harbour, HotelRole.Manager), ("Viewer", Orchid, HotelRole.Viewer),
        ("Desk", Orchid, HotelRole.FrontDesk), ("Supervisor", Orchid, HotelRole.Supervisor), ("Inspector", Orchid, HotelRole.Supervisor),
        ("Worker", Orchid, HotelRole.Housekeeper), ("WorkerTwo", Orchid, HotelRole.Housekeeper), ("Maintenance", Orchid, HotelRole.Maintenance)
    ];

    public static Guid OrchidId => Orchid.Id;
    public static IEnumerable<string> UserNames => Accounts.Select(x => x.Name);

    public static async Task RunAsync(StaffDbContext db, UserManager<Staff> users, IConfiguration config)
    {
        foreach (var hotel in new[] { Orchid, Harbour })
            if (!await db.Hotels.AnyAsync(h => h.Id == hotel.Id)) db.Add(hotel);
        await db.SaveChangesAsync();
        foreach (var (name, hotel, role) in Accounts)
        {
            var user = await users.FindByNameAsync(name);
            if (user is not null) continue;
            await using var tx = await db.Database.BeginTransactionAsync();
            user = new Staff { Id = Guid.NewGuid(), UserName = name };
            var result = await users.CreateAsync(user, config["Seed:" + name] ?? throw new InvalidOperationException("Missing seed password"));
            if (!result.Succeeded) throw new InvalidOperationException("Unable to create staff account");
            db.Memberships.Add(new Membership { UserId = user.Id, TenantId = hotel.Id, Active = true, Role = role });
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
    }
}
