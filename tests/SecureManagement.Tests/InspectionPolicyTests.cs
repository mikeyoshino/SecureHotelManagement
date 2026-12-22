using SecureManagement.Housekeeping.Domain;
using SecureManagement.SharedKernel.Tenancy;

public class InspectionPolicyTests
{
    [Fact]
    public void Selective_is_additive_and_strict_is_default()
    {
        var id = Guid.NewGuid();
        var p = new InspectionPolicy();
        Assert.True(p.Evaluate(id,false,false).Required);
        p.Mode="Selective";
        p.Types=[id]; p.Vip=true; p.Repair=true;
        Assert.Equal(3,p.Evaluate(id,true,true).Reasons.Length);
        Assert.False(p.Evaluate(Guid.Empty,false,false).Required);
        var job = new CleaningJob();
        job.Require(p.Evaluate(id,false,false));
        p.Mode="Standard";
        job.Require(p.Evaluate(id,false,false));
        Assert.True(job.ReviewRequired);
    }
}

public class WorkCycleTests
{
    [Fact]
    public void Dnd_reassignment_and_rework_protect_all_participants()
    {
        var a=Guid.NewGuid(); var b=Guid.NewGuid(); var reviewer=Guid.NewGuid();
        var job = new CleaningJob { Assignee=a, ReviewRequired=true };
        Assert.Throws<OperationFailure>(()=>job.Start(a,true));
        job.Start(a,false);
        job.Assign(b,"changed shift");
        job.Start(b,false);
        Assert.Throws<OperationFailure>(()=>job.Finish(b,true));
        job.Finish(b,false);
        Assert.False(job.CanInspect(a));
        Assert.False(job.CanInspect(b));
        Assert.True(job.CanInspect(reviewer));
        job.Inspect(reviewer,false,"dust");
        Assert.Equal("Rework",job.State);
        job.Start(b,false);
        job.Finish(b,false);
        job.Inspect(reviewer,true,"");
        Assert.True(job.Closed);
        Assert.Null(job.Assignee);
    }
}
