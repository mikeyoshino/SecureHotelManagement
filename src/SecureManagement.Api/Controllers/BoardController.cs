using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;

namespace SecureManagement.Api.Controllers;

[ApiController]
public sealed class BoardController(ISender sender) : ControllerBase
{
    [HttpGet(GetBoardRequest.Route), Authorize(Policy = StaffPermissions.Board)]
    public Task<BoardResponse> GetBoard([FromQuery] BoardFilter filter, CancellationToken ct) =>
        sender.Send(new GetBoardQuery(new(filter)), ct);

    [HttpGet(GetBoardRevisionRequest.Route), Authorize(Policy = StaffPermissions.Board)]
    public Task<RevisionResponse> GetBoardRevision(CancellationToken ct) =>
        sender.Send(new GetBoardRevisionQuery(new()), ct);

    [HttpGet(GetBoardRoomRequest.Route), Authorize(Policy = StaffPermissions.Board)]
    public Task<RoomDrawer> GetBoardRoom([FromRoute] Guid id, CancellationToken ct) =>
        sender.Send(new GetBoardRoomQuery(new(id)), ct);

    [HttpGet(GetSetupRequest.Route), Authorize(Policy = StaffPermissions.Setup)]
    public Task<SetupResponse> GetSetup(CancellationToken ct) =>
        sender.Send(new GetSetupQuery(new()), ct);

    [HttpPost(QuoteRoomsRequest.Route), Authorize(Policy = StaffPermissions.Guests)]
    public Task<QuoteResponse> QuoteRooms([FromBody] QuoteRoomsRequest request, CancellationToken ct) =>
        sender.Send(new QuoteRoomsQuery(request), ct);
}
