using MediatR;
using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Authorization;

namespace SecureManagement.Api.Features.Rooms;

public sealed record GetBoardRoomQuery(GetBoardRoomRequest Input) : IRequest<RoomDrawer>, IHotelOperation
{
    public string Permission => StaffPermissions.Board;
}
