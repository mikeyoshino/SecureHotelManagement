using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureManagement.Contracts.Rooms;

namespace SecureManagement.Api.Controllers;

[ApiController, Authorize(Policy = StaffPermissions.Board)]
public sealed class ClosuresController(ISender sender) : ControllerBase
{
    [HttpPost(CloseRoomRequest.Route)]
    public Task<MutationResult> CloseRoom([FromBody] CloseRoomRequest input, CancellationToken ct) =>
        sender.Send(new Features.Closures.CloseRoom.CloseRoomCommand(input), ct);

    [HttpPost(ReturnRoomRequest.Route)]
    public Task<MutationResult> ReturnRoom([FromBody] ReturnRoomRequest input, CancellationToken ct) =>
        sender.Send(new Features.Closures.ReturnRoom.ReturnRoomCommand(input), ct);
}
