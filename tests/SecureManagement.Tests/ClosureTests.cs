using SecureManagement.Maintenance.Domain;
using SecureManagement.SharedKernel.Tenancy;
public class ClosureTests
{
    [Fact]
    public void Return_requires_completed_repair_and_defers_cleaning_once()
    {
        var closure=new Closure { Mode="OOS" };
        Assert.Throws<OperationFailure>(()=>closure.Return(false,true));
        closure.Return(true,true);
        Assert.True(closure.TakeDeferred());
        Assert.False(closure.TakeDeferred());
    }
}
