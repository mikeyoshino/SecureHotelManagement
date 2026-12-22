using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Reservations.ConfirmRooms;

public sealed class ConfirmRoomsHandler(RoomWriter writer, FrontDesk service)
    : IRequestHandler<ConfirmRoomsCommand, MutationResult>
{
    public Task<MutationResult> Handle(ConfirmRoomsCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Guests, () => service.ConfirmRooms(command.Input), ct);
}
