using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Rooms.Persistence;

internal sealed class RoomsDesignFactory : IDesignTimeDbContextFactory<RoomsDbContext>, ITenantContext
{
    public Guid TenantId => throw new InvalidOperationException("Design time only");
    public Guid UserId => throw new InvalidOperationException("Design time only");
    public RoomsDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<RoomsDbContext>();
        RoomsDbContext.Configure(options, "Host=localhost;Database=hotel");
        return new RoomsDbContext(options.Options, this);
    }
}
