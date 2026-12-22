namespace SecureManagement.SharedKernel.Tenancy;

public interface IHotelTransaction
{
    Task<T> RunAsync<T>(Func<Task<T>> next, CancellationToken ct);
}
