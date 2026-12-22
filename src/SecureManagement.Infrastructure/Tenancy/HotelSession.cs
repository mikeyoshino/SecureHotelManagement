using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace SecureManagement.Infrastructure.Tenancy;

public sealed class HotelSession(string connectionString) : IAsyncDisposable, IDisposable
{
    public NpgsqlConnection Connection { get; } = new(connectionString);
    public ValueTask DisposeAsync() => Connection.DisposeAsync();
    public void Dispose() => Connection.Dispose();
    public static Task EnlistAsync(DbContext context, IDbContextTransaction tx, CancellationToken ct) =>
        context.Database.UseTransactionAsync(tx.GetDbTransaction(), ct);
}
