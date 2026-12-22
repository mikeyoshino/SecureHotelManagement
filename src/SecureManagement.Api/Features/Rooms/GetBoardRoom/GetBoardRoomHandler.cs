using MediatR;
using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Authorization;

namespace SecureManagement.Api.Features.Rooms;

public sealed class GetBoardRoomHandler(BoardReader reader) : IRequestHandler<GetBoardRoomQuery, RoomDrawer>
{
    public Task<RoomDrawer> Handle(GetBoardRoomQuery q, CancellationToken ct) => reader.DrawerAsync(q.Input.Id, ct);
}
