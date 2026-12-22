namespace SecureManagement.SharedKernel.Tenancy;

public sealed class OperationFailure(string message, int status = 409) : Exception(message)
{
    public int Status { get; } = status;
    public static void Require(bool valid, string reason, int status = 409)
    {
        if (!valid) throw new OperationFailure(reason, status);
    }
    public static OperationFailure Missing() => new("ไม่พบข้อมูล", 404);
}
