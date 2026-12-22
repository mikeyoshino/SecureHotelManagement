using Microsoft.EntityFrameworkCore;
using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Infrastructure.Tenancy;

public sealed class TenantTransaction<TContext>(TContext db, ITenantContext tenant, IEnumerable<DbContext> modules) : IHotelTransaction
    where TContext : DbContext, ITenantStore
{
    public TenantTransaction(TContext db, ITenantContext tenant) : this(db,tenant,[]) { }

    public async Task<T> RunAsync<T>(Func<Task<T>> next, CancellationToken ct)
    {
        if (tenant.TenantId == Guid.Empty || tenant.UserId == Guid.Empty)
            throw new UnauthorizedAccessException();

        // All operational reads see one snapshot. Conflicting updates return a retryable 409.
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        var participants = modules.ToArray();
        var hotel = tenant.TenantId.ToString("D");
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT set_config('app.tenant_id', {hotel}, true)", ct);
        try
        {
            foreach (var module in participants) await HotelSession.EnlistAsync(module, transaction, ct);
            var response = await next();
            await db.SaveChangesAsync(ct);
            foreach (var module in participants) await module.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return response;
        }
        finally
        {
            db.ChangeTracker.Clear();
            foreach (var module in participants)
            {
                module.ChangeTracker.Clear();
                await module.Database.UseTransactionAsync(null, CancellationToken.None);
            }
        }
    }
}
