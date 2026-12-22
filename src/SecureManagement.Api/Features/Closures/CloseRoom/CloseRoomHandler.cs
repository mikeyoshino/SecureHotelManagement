using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Closures.CloseRoom;

public sealed class CloseRoomHandler(RoomWriter writer, RoomOperations service)
    : IRequestHandler<CloseRoomCommand, MutationResult>
{
    public Task<MutationResult> Handle(CloseRoomCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Repair, () => service.CloseRoom(command.Input), ct);
}
