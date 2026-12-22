namespace SecureManagement.SharedKernel.Authorization;

public interface IHotelOperation
{
    string Permission { get; }
}

public interface IAuditedWrite<in T> : IHotelOperation
{
    Guid ResourceId(T result);
}

public interface IHotelAccess
{
    Task<bool> AllowedAsync(string permission, CancellationToken ct);
}
