using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Guests.Domain;

public sealed class Guest
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
}
