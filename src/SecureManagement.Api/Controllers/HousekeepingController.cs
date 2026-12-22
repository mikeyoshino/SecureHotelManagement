using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureManagement.Contracts.Rooms;

namespace SecureManagement.Api.Controllers;

[ApiController, Authorize(Policy = StaffPermissions.Board)]
public sealed class HousekeepingController(ISender sender) : ControllerBase
{
    [HttpPost(SendToCleaningRequest.Route)]
    public Task<MutationResult> SendToCleaning([FromBody] SendToCleaningRequest input, CancellationToken ct) =>
        sender.Send(new Features.Housekeeping.SendToCleaning.SendToCleaningCommand(input), ct);

    [HttpPost(AssignWorkerRequest.Route)]
    public Task<MutationResult> AssignWorker([FromBody] AssignWorkerRequest input, CancellationToken ct) =>
        sender.Send(new Features.Housekeeping.AssignWorker.AssignWorkerCommand(input), ct);

    [HttpPost(StartCleaningRequest.Route)]
    public Task<MutationResult> StartCleaning([FromBody] StartCleaningRequest input, CancellationToken ct) =>
        sender.Send(new Features.Housekeeping.StartCleaning.StartCleaningCommand(input), ct);

    [HttpPost(FinishCleaningRequest.Route)]
    public Task<MutationResult> FinishCleaning([FromBody] FinishCleaningRequest input, CancellationToken ct) =>
        sender.Send(new Features.Housekeeping.FinishCleaning.FinishCleaningCommand(input), ct);

    [HttpPost(InspectRoomRequest.Route)]
    public Task<MutationResult> InspectRoom([FromBody] InspectRoomRequest input, CancellationToken ct) =>
        sender.Send(new Features.Housekeeping.InspectRoom.InspectRoomCommand(input), ct);
}
