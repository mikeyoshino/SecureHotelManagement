using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureManagement.Contracts.Rooms;

namespace SecureManagement.Api.Controllers;

[ApiController, Authorize(Policy = StaffPermissions.Board)]
public sealed class ReservationsController(ISender sender) : ControllerBase
{
    [HttpPost(HoldRoomsRequest.Route)]
    public Task<MutationResult> HoldRooms([FromBody] HoldRoomsRequest input, CancellationToken ct) =>
        sender.Send(new Features.Reservations.HoldRooms.HoldRoomsCommand(input), ct);

    [HttpPost(ConfirmRoomsRequest.Route)]
    public Task<MutationResult> ConfirmRooms([FromBody] ConfirmRoomsRequest input, CancellationToken ct) =>
        sender.Send(new Features.Reservations.ConfirmRooms.ConfirmRoomsCommand(input), ct);

    [HttpPost(ReleaseHoldRequest.Route)]
    public Task<MutationResult> ReleaseHold([FromBody] ReleaseHoldRequest input, CancellationToken ct) =>
        sender.Send(new Features.Reservations.ReleaseHold.ReleaseHoldCommand(input), ct);

    [HttpPost(EditReservationRequest.Route)]
    public Task<MutationResult> EditReservation([FromBody] EditReservationRequest input, CancellationToken ct) =>
        sender.Send(new Features.Reservations.EditReservation.EditReservationCommand(input), ct);

    [HttpPost(ReassignRoomRequest.Route)]
    public Task<MutationResult> ReassignRoom([FromBody] ReassignRoomRequest input, CancellationToken ct) =>
        sender.Send(new Features.Reservations.ReassignRoom.ReassignRoomCommand(input), ct);

    [HttpPost(RequestCancellationRequest.Route)]
    public Task<MutationResult> RequestCancellation([FromBody] RequestCancellationRequest input, CancellationToken ct) =>
        sender.Send(new Features.Reservations.RequestCancellation.RequestCancellationCommand(input), ct);

    [HttpPost(DecideCancellationRequest.Route)]
    public Task<MutationResult> DecideCancellation([FromBody] DecideCancellationRequest input, CancellationToken ct) =>
        sender.Send(new Features.Reservations.DecideCancellation.DecideCancellationCommand(input), ct);
}
