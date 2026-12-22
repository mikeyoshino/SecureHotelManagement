using MediatR;
using Microsoft.EntityFrameworkCore;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Rooms.Persistence;

namespace SecureManagement.Rooms.Features.ListRooms;

internal sealed class ListRoomsHandler(RoomsDbContext db, IRoomScope scope) : IRequestHandler<ListRoomsQuery, RoomResponse[]>
{
    public Task<RoomResponse[]> Handle(ListRoomsQuery request, CancellationToken ct) =>
        ReadAsync(request,ct);

    private async Task<RoomResponse[]> ReadAsync(ListRoomsQuery request, CancellationToken ct)
    {
        var ids = await scope.AssignedOnlyAsync(ct);
        var rooms = ids == null ? db.Rooms.AsQueryable() : db.Rooms.Where(r=>ids.Contains(r.Id));
        return await rooms.OrderBy(r => r.Number).Select(r => new RoomResponse(r.Id, r.Number)).ToArrayAsync(ct);
    }
}
