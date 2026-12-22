using MediatR;
using Microsoft.EntityFrameworkCore;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Rooms.Persistence;

namespace SecureManagement.Rooms.Features.GetRoom;

internal sealed class GetRoomHandler(RoomsDbContext db, IRoomScope scope) : IRequestHandler<GetRoomQuery, RoomResponse?>
{
    public Task<RoomResponse?> Handle(GetRoomQuery request, CancellationToken ct) =>
        ReadAsync(request,ct);

    private async Task<RoomResponse?> ReadAsync(GetRoomQuery request, CancellationToken ct)
    {
        var ids = await scope.AssignedOnlyAsync(ct);
        var rooms = ids == null ? db.Rooms.AsQueryable() : db.Rooms.Where(r=>ids.Contains(r.Id));
        return await rooms.Where(r => r.Id == request.Id)
            .Select(r => new RoomResponse(r.Id, r.Number)).SingleOrDefaultAsync(ct);
    }
}
