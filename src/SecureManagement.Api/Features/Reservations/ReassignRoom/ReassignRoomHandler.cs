using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Reservations.ReassignRoom;

public sealed class ReassignRoomHandler(RoomWriter writer, FrontDesk service)
    : IRequestHandler<ReassignRoomCommand, MutationResult>
{
    public Task<MutationResult> Handle(ReassignRoomCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Guests, () => service.ReassignRoom(command.Input), ct);
}
