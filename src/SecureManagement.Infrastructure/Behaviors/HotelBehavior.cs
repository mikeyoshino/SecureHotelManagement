using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Http;
using SecureManagement.SharedKernel.Authorization;
using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Infrastructure.Behaviors;

public sealed class HotelBehavior<TRequest, TResponse>(
    IHotelAccess access, ITenantContext tenant, ITenantStore store,
    IHotelTransaction transaction, IHttpContextAccessor http, IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest,TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (request is not IHotelOperation operation || !await access.AllowedAsync(operation.Permission, ct))
            throw new UnauthorizedAccessException();
        foreach (var validator in validators)
            await validator.ValidateAndThrowAsync(request, ct);

        return await transaction.RunAsync(async () =>
        {
            var result = await next(ct);
            if (request is IAuditedWrite<TResponse> write)
                store.Audit(tenant.UserId, operation.Permission, write.ResourceId(result),
                    http.HttpContext?.TraceIdentifier ?? Guid.NewGuid().ToString());
            return result;
        }, ct);
    }
}
