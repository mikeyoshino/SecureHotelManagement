using Microsoft.EntityFrameworkCore;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Identity.Persistence;

namespace SecureManagement.Identity;

public sealed class StaffDirectory(StaffDbContext db)
{
    public async Task<(string Hotel, string Staff)> ProfileAsync(Guid hotel, Guid actor, CancellationToken ct)
    {
        var profile = await (from m in db.Memberships
                             join u in db.Users on m.UserId equals u.Id
                             join h in db.Hotels on m.TenantId equals h.Id
                             where m.Active && m.UserId == actor && m.TenantId == hotel
                             select new { Hotel = h.Name, Staff = u.UserName }).SingleOrDefaultAsync(ct);
        if (profile is null) throw new UnauthorizedAccessException();
        return (profile.Hotel, profile.Staff ?? "");
    }

    public Task<StaffChoice[]> WorkersAsync(Guid hotel, CancellationToken ct) =>
        (from m in db.Memberships
         join u in db.Users on m.UserId equals u.Id
         where m.Active && m.TenantId == hotel &&
             (m.Role == HotelRole.Housekeeper || m.Role == HotelRole.Supervisor || m.Role == HotelRole.Manager) &&
             db.Memberships.Count(x => x.UserId == m.UserId && x.Active) == 1
         orderby u.UserName
         select new StaffChoice(m.UserId, u.UserName!)).ToArrayAsync(ct);
}
