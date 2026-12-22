using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Housekeeping.Domain;

public sealed class CleaningJob
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public Guid RoomId { get; init; }
    public string State { get; set; } = "Dirty";
    public bool Closed { get; set; }
    public bool Suspended { get; set; }
    public Guid? Assignee { get; set; }
    public Guid? Submitter { get; set; }
    public Guid[] Workers { get; set; } = [];
    public Guid? Inspector { get; set; }
    public Guid? Predecessor { get; set; }
    public bool ReviewRequired { get; set; }
    public string[] Decisions { get; set; } = [];
    public bool Urgent { get; set; }
    public bool PostMaintenance { get; set; }
    public string Task { get; set; } = "ทำความสะอาด";
    public string Reason { get; set; } = "";
    public string[] History { get; set; } = [];
    public DateTimeOffset Created { get; init; }

    public void Require(InspectionDecision decision)
    {
        ReviewRequired |= decision.Required;
        Decisions = [.. Decisions, $"{decision.Revision}:{string.Join(',', decision.Reasons)}"];
    }
    public void Assign(Guid worker, string reason)
    {
        OperationFailure.Require(!Closed && !Suspended && State != "PendingInspection" && worker != Assignee, "มอบหมายไม่ได้");
        if (State == "Cleaning")
        {
            OperationFailure.Require(!string.IsNullOrWhiteSpace(reason), "กรุณาระบุเหตุผล", 400);
            History = [.. History, $"Reassign {Assignee}: {reason}"];
            State = "Dirty";
        }
        Assignee = worker;
    }
    public void Start(Guid actor, bool dnd)
    {
        OperationFailure.Require(actor == Assignee, "เฉพาะผู้รับผิดชอบ", 403);
        OperationFailure.Require(!Closed && !Suspended && !dnd && State is "Dirty" or "Rework", "เริ่มทำห้องไม่ได้");
        Workers = Workers.Append(actor).Distinct().ToArray();
        State = "Cleaning";
    }
    public void Finish(Guid actor, bool dnd)
    {
        OperationFailure.Require(actor == Assignee, "เฉพาะผู้รับผิดชอบ", 403);
        OperationFailure.Require(!Closed && !Suspended && !dnd && State == "Cleaning", "ยังส่งงานไม่ได้");
        Submitter = actor;
        if (ReviewRequired) State = "PendingInspection";
        else Accept();
    }
    public bool CanInspect(Guid actor) => !Closed && !Suspended && State == "PendingInspection" &&
        actor != Assignee && actor != Submitter && !Workers.Contains(actor);
    public void Inspect(Guid actor, bool pass, string reason)
    {
        OperationFailure.Require(CanInspect(actor), "ต้องตรวจโดยบุคคลอื่น", 403);
        if (pass) { Inspector = actor; Accept(); }
        else
        {
            OperationFailure.Require(!string.IsNullOrWhiteSpace(reason), "ระบุเหตุผลที่ต้องแก้ไข", 400);
            Reason = reason;
            History = [.. History, $"Rework {actor}: {reason}"];
            State = "Rework";
        }
    }
    private void Accept()
    {
        Closed = true;
        State = "Clean";
        Assignee = null;
        Urgent = false;
    }
}
