using SecureManagement.Reservations.Domain;
public class StayWindowTests
{
    [Fact]
    public void Expiry_and_adjacent_dates()
    {
        var date=new DateOnly(2026,12,22);
        var now=DateTimeOffset.UtcNow;
        var a=new Allocation { Arrival=date, Departure=date.AddDays(1), Status="Held", Expires=now.AddMinutes(30) };
        Assert.False(a.Overlaps(date.AddDays(1),date.AddDays(2)));
        Assert.True(a.Active(now.AddMinutes(29)));
        Assert.False(a.Active(now.AddMinutes(30)));
    }

    [Fact]
    public void Overdue_blocks_rolling_local_night_only()
    {
        var date=new DateOnly(2026,12,22);
        var stay=new Stay { Departure=date };
        Assert.False(stay.Overdue(date.ToDateTime(new(11,59)),new(12,0)));
        Assert.True(stay.Overdue(date.ToDateTime(new(12,0)),new(12,0)));
        Assert.True(stay.Blocks(date.AddDays(1),date.AddDays(1).ToDateTime(default),new(12,0)));
        Assert.False(stay.Blocks(date.AddDays(2),date.AddDays(1).ToDateTime(default),new(12,0)));
    }
}
