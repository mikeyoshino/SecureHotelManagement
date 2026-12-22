using MediatR;
using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Authorization;

namespace SecureManagement.Api.Features.Rooms;

public sealed record GetBoardQuery(GetBoardRequest Input) : IRequest<BoardResponse>, IHotelOperation
{
    public string Permission => StaffPermissions.Board;
}
