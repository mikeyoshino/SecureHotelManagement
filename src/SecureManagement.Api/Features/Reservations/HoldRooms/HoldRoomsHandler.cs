using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Reservations.HoldRooms;

public sealed class HoldRoomsHandler(RoomWriter writer, FrontDesk service)
    : IRequestHandler<HoldRoomsCommand, MutationResult>
{
    public Task<MutationResult> Handle(HoldRoomsCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Guests, () => service.HoldRooms(command.Input), ct);
}
