using MediatR;
using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Authorization;

namespace SecureManagement.Rooms.Features.GetRoom;

public sealed record GetRoomQuery(Guid Id) : IRequest<RoomResponse?>, IHotelOperation
{
    public string Permission => StaffPermissions.Board;
}
