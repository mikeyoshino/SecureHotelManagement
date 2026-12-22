namespace SecureManagement.SharedKernel.Tenancy;

public interface ITenantContext
{
    Guid TenantId { get; }
    Guid UserId { get; }
}
