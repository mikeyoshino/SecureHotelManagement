using MediatR;
using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Authorization;

namespace SecureManagement.Api.Features.Rooms;

public sealed record GetBoardRevisionQuery(GetBoardRevisionRequest Input) : IRequest<RevisionResponse>, IHotelOperation
{
    public string Permission => StaffPermissions.Board;
}
