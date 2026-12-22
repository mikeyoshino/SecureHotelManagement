using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Tenancy;
public class ReservationTests
{
    [Theory]
    [InlineData(0,1)]
    [InlineData(61,1)]
    [InlineData(5,11)]
    public void Reject_invalid_quote_limits(int nights,int count)
    {
        var start = new DateOnly(2026,12,22);
        Assert.Throws<OperationFailure>(()=>FrontDesk.Validate(new BookingInput{Arrival=start,Departure=start.AddDays(nights),Quantity=count},start));
    }
}
