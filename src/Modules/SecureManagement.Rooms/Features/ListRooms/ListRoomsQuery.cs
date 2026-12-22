using MediatR;
using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Authorization;

namespace SecureManagement.Rooms.Features.ListRooms;

public sealed record ListRoomsQuery : IRequest<RoomResponse[]>, IHotelOperation
{
    public string Permission => StaffPermissions.Board;
}
