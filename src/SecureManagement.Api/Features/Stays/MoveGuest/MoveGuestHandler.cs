using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Stays.MoveGuest;

public sealed class MoveGuestHandler(RoomWriter writer, FrontDesk service)
    : IRequestHandler<MoveGuestCommand, MutationResult>
{
    public Task<MutationResult> Handle(MoveGuestCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Guests, () => service.MoveGuest(command.Input), ct);
}
