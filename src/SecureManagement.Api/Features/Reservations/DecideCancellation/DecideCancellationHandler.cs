using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Reservations.DecideCancellation;

public sealed class DecideCancellationHandler(RoomWriter writer, FrontDesk service)
    : IRequestHandler<DecideCancellationCommand, MutationResult>
{
    public Task<MutationResult> Handle(DecideCancellationCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Cancel, () => service.DecideCancellation(command.Input), ct);
}
