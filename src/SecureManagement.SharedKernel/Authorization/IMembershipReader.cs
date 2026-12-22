namespace SecureManagement.SharedKernel.Authorization;

public sealed record ActiveMembership(Guid TenantId, IReadOnlySet<string> Permissions);

public interface IMembershipReader
{
    Task<ActiveMembership?> FindActiveAsync(Guid userId, CancellationToken ct);
}
