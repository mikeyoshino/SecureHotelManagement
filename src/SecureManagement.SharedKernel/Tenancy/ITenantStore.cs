namespace SecureManagement.SharedKernel.Tenancy;

public interface ITenantStore
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    void Audit(Guid actor, string action, Guid resource, string correlation);
}
