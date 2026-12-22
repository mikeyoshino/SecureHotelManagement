using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureManagement.Contracts.Rooms;

namespace SecureManagement.Api.Controllers;

[ApiController, Authorize(Policy = StaffPermissions.Board)]
public sealed class RoomSetupController(ISender sender) : ControllerBase
{
    [HttpPost(SaveBuildingRequest.Route)]
    public Task<MutationResult> SaveBuilding([FromBody] SaveBuildingRequest input, CancellationToken ct) =>
        sender.Send(new Features.RoomSetup.SaveBuilding.SaveBuildingCommand(input), ct);

    [HttpPost(SaveFloorRequest.Route)]
    public Task<MutationResult> SaveFloor([FromBody] SaveFloorRequest input, CancellationToken ct) =>
        sender.Send(new Features.RoomSetup.SaveFloor.SaveFloorCommand(input), ct);

    [HttpPost(SaveAmenityRequest.Route)]
    public Task<MutationResult> SaveAmenity([FromBody] SaveAmenityRequest input, CancellationToken ct) =>
        sender.Send(new Features.RoomSetup.SaveAmenity.SaveAmenityCommand(input), ct);

    [HttpPost(SaveRoomTypeRequest.Route)]
    public Task<MutationResult> SaveRoomType([FromBody] SaveRoomTypeRequest input, CancellationToken ct) =>
        sender.Send(new Features.RoomSetup.SaveRoomType.SaveRoomTypeCommand(input), ct);

    [HttpPost(RemoveSetupItemRequest.Route)]
    public Task<MutationResult> RemoveSetupItem([FromBody] RemoveSetupItemRequest input, CancellationToken ct) =>
        sender.Send(new Features.RoomSetup.RemoveSetupItem.RemoveSetupItemCommand(input), ct);

    [HttpPost(SaveRoomRequest.Route)]
    public Task<MutationResult> SaveRoom([FromBody] SaveRoomRequest input, CancellationToken ct) =>
        sender.Send(new Features.RoomSetup.SaveRoom.SaveRoomCommand(input), ct);

    [HttpPost(RetireRoomRequest.Route)]
    public Task<MutationResult> RetireRoom([FromBody] RetireRoomRequest input, CancellationToken ct) =>
        sender.Send(new Features.RoomSetup.RetireRoom.RetireRoomCommand(input), ct);

    [HttpPost(SavePolicyRequest.Route)]
    public Task<MutationResult> SavePolicy([FromBody] SavePolicyRequest input, CancellationToken ct) =>
        sender.Send(new Features.RoomSetup.SavePolicy.SavePolicyCommand(input), ct);
}
