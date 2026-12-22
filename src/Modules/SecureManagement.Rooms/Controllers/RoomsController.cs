using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Rooms.Features.CreateRoom;
using SecureManagement.Rooms.Features.GetRoom;
using SecureManagement.Rooms.Features.ListRooms;

namespace SecureManagement.Rooms.Controllers;

[ApiController]
public sealed class RoomsController(ISender sender) : ControllerBase
{
    [HttpGet(ListRoomsRequest.Route), Authorize(Policy = StaffPermissions.Board)]
    public async Task<ActionResult<RoomResponse[]>> List(CancellationToken ct) =>
        Ok(await sender.Send(new ListRoomsQuery(), ct));

    [HttpGet(GetRoomRequest.Route), Authorize(Policy = StaffPermissions.Board)]
    public async Task<ActionResult<RoomResponse>> Get([FromRoute] Guid id, CancellationToken ct)
    {
        var room = await sender.Send(new GetRoomQuery(id), ct);
        return room is null ? NotFound() : Ok(room);
    }

    [HttpPost(CreateRoomRequest.Route), Authorize(Policy = RoomPermissions.Create)]
    public async Task<ActionResult<RoomResponse>> Create([FromBody] CreateRoomRequest request, CancellationToken ct)
    {
        var room = await sender.Send(new CreateRoomCommand(request.Number), ct);
        return Created("/" + GetRoomRequest.BuildRoute(room.Id), room);
    }
}
