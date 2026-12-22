using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace SecureManagement.Api;

internal sealed class ApiErrors : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            UnauthorizedAccessException => (403, "Access denied"),
            ValidationException => (400, "ข้อมูลไม่ถูกต้อง"),
            SharedKernel.Tenancy.OperationFailure failure => (failure.Status, failure.Message),
            DbUpdateConcurrencyException => (409, "ข้อมูลมีการเปลี่ยนแปลง"),
            PostgresException { SqlState: "40001" or "40P01" } => (409, "ข้อมูลมีการเปลี่ยนแปลง"),
            DbUpdateException { InnerException: PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "uq_room_number" } }
                => (409, "The room number is already in use"),
            DbUpdateException { InnerException: PostgresException { SqlState: "40001" or "40P01" or "23505" or "23P01" or "23503" } }
                => (409, "ข้อมูลซ้ำหรือมีการเปลี่ยนแปลง"),
            _ => (500, "The request could not be completed")
        };
        await Results.Problem(title: title, statusCode: status).ExecuteAsync(context);
        return true;
    }
}
