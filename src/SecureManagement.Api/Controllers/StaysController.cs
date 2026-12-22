using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureManagement.Contracts.Rooms;

namespace SecureManagement.Api.Controllers;

[ApiController, Authorize(Policy = StaffPermissions.Board)]
public sealed class StaysController(ISender sender) : ControllerBase
{
    [HttpPost(QueueArrivalRequest.Route)]
    public Task<MutationResult> QueueArrival([FromBody] QueueArrivalRequest input, CancellationToken ct) =>
        sender.Send(new Features.Stays.QueueArrival.QueueArrivalCommand(input), ct);

    [HttpPost(CheckInRequest.Route)]
    public Task<MutationResult> CheckIn([FromBody] CheckInRequest input, CancellationToken ct) =>
        sender.Send(new Features.Stays.CheckIn.CheckInCommand(input), ct);

    [HttpPost(SetDndRequest.Route)]
    public Task<MutationResult> SetDnd([FromBody] SetDndRequest input, CancellationToken ct) =>
        sender.Send(new Features.Stays.SetDnd.SetDndCommand(input), ct);

    [HttpPost(ChangeDepartureRequest.Route)]
    public Task<MutationResult> ChangeDeparture([FromBody] ChangeDepartureRequest input, CancellationToken ct) =>
        sender.Send(new Features.Stays.ChangeDeparture.ChangeDepartureCommand(input), ct);

    [HttpPost(MoveGuestRequest.Route)]
    public Task<MutationResult> MoveGuest([FromBody] MoveGuestRequest input, CancellationToken ct) =>
        sender.Send(new Features.Stays.MoveGuest.MoveGuestCommand(input), ct);

    [HttpPost(CheckOutRequest.Route)]
    public Task<MutationResult> CheckOut([FromBody] CheckOutRequest input, CancellationToken ct) =>
        sender.Send(new Features.Stays.CheckOut.CheckOutCommand(input), ct);
}
