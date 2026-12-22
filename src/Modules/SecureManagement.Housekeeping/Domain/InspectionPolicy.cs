using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Housekeeping.Domain;

public sealed record InspectionDecision(long Revision, string[] Reasons)
{
    public bool Required => Reasons.Length > 0;
}

public sealed class InspectionPolicy
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public string Mode { get; set; } = "Strict";
    public Guid[] Types { get; set; } = [];
    public bool Vip { get; set; }
    public bool Repair { get; set; }
    public long Revision { get; set; }
    public InspectionDecision Evaluate(Guid type, bool vip, bool postMaintenance)
    {
        List<string> reasons = [];
        if (Mode == "Strict") reasons.Add("Strict");
        if (Mode == "Selective")
        {
            if (Types.Contains(type)) reasons.Add("Type");
            if (Vip && vip) reasons.Add("VIP");
            if (Repair && postMaintenance) reasons.Add("Maintenance");
        }
        return new(Revision, reasons.ToArray());
    }
}
