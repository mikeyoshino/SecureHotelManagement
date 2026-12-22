using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Reservations.ReleaseHold;

public sealed class ReleaseHoldHandler(RoomWriter writer, FrontDesk service)
    : IRequestHandler<ReleaseHoldCommand, MutationResult>
{
    public Task<MutationResult> Handle(ReleaseHoldCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Guests, () => service.ReleaseHold(command.Input), ct);
}
