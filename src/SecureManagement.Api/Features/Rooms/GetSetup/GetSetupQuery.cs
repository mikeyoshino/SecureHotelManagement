using MediatR;
using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Authorization;

namespace SecureManagement.Api.Features.Rooms;

public sealed record GetSetupQuery(GetSetupRequest Input) : IRequest<SetupResponse>, IHotelOperation
{
    public string Permission => StaffPermissions.Setup;
}
