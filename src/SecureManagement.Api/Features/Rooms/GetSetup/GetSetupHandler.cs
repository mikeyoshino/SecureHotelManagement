using MediatR;
using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Authorization;

namespace SecureManagement.Api.Features.Rooms;

public sealed class GetSetupHandler(SetupService service) : IRequestHandler<GetSetupQuery, SetupResponse>
{
    public Task<SetupResponse> Handle(GetSetupQuery q, CancellationToken ct) => service.ReadAsync(ct);
}
