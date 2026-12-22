using MediatR;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Rooms.Domain;
using SecureManagement.Rooms.Persistence;
using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Rooms.Features.CreateRoom;

internal sealed class CreateRoomHandler(RoomsDbContext db, ITenantContext tenant)
    : IRequestHandler<CreateRoomCommand, RoomResponse>
{
    public Task<RoomResponse> Handle(CreateRoomCommand request, CancellationToken ct)
    {
        var room = Room.Create(tenant.TenantId, request.Number);
        db.Rooms.Add(room);
        return Task.FromResult(new RoomResponse(room.Id, room.Number));
    }
}
