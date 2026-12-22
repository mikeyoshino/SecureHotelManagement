using Microsoft.EntityFrameworkCore;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Identity.Persistence;
using SecureManagement.SharedKernel.Authorization;

namespace SecureManagement.Identity;

public sealed class MembershipReader(StaffDbContext db) : IMembershipReader
{
    public async Task<ActiveMembership?> FindActiveAsync(Guid userId, CancellationToken ct)
    {
        var matches = await db.Memberships.AsNoTracking()
            .Where(m => m.UserId == userId && m.Active).Take(2).ToListAsync(ct);
        if (matches.Count != 1) return null;
        var membership = matches[0];
        var permissions = StaffPermissions.For(membership.Role);
        if (permissions.Count == 0) return null;
        return new ActiveMembership(membership.TenantId, permissions);
    }
}
