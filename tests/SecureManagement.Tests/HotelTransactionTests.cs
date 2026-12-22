using SecureManagement.Infrastructure.Tenancy;
public class HotelTransactionTests
{
    [Fact]
    public async Task Connection_is_scoped_and_reused()
    {
        await using var a = new HotelSession("Host=localhost");
        await using var b = new HotelSession("Host=localhost");
        Assert.Same(a.Connection, a.Connection);
        Assert.NotSame(a.Connection, b.Connection);
    }
}
