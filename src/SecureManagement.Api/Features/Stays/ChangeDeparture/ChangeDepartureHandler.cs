using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Stays.ChangeDeparture;

public sealed class ChangeDepartureHandler(RoomWriter writer, FrontDesk service)
    : IRequestHandler<ChangeDepartureCommand, MutationResult>
{
    public Task<MutationResult> Handle(ChangeDepartureCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Guests, () => service.ChangeDeparture(command.Input), ct);
}
