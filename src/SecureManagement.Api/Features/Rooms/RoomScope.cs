using Microsoft.EntityFrameworkCore;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Housekeeping.Domain;
using SecureManagement.Housekeeping.Persistence;
using SecureManagement.Rooms.Features;
using SecureManagement.SharedKernel.Authorization;
using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Api.Features.Rooms;

public sealed class RoomScope(IMembershipReader reader, ITenantContext tenant, HousekeepingDbContext jobs) : IRoomScope
{
    public async Task<IReadOnlySet<string>> GrantsAsync(CancellationToken ct)
    {
        var membership = await reader.FindActiveAsync(tenant.UserId, ct);
        if (membership?.TenantId != tenant.TenantId) throw new UnauthorizedAccessException();
        return membership.Permissions;
    }
    public async Task<Guid[]?> AssignedOnlyAsync(CancellationToken ct)
    {
        return await AssignedOnlyAsync(await GrantsAsync(ct), ct);
    }
    public async Task<Guid[]?> AssignedOnlyAsync(IReadOnlySet<string> permissions, CancellationToken ct)
    {
        if (permissions.Contains(RoomPermissions.View)) return null;
        if (!permissions.Contains(StaffPermissions.Assigned)) throw new UnauthorizedAccessException();
        return await jobs.Set<CleaningJob>().Where(x => !x.Closed && x.Assignee == tenant.UserId)
            .Select(x => x.RoomId).ToArrayAsync(ct);
    }
}
