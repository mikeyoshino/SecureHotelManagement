using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Housekeeping.InspectRoom;

public sealed class InspectRoomHandler(RoomWriter writer, RoomOperations service)
    : IRequestHandler<InspectRoomCommand, MutationResult>
{
    public Task<MutationResult> Handle(InspectRoomCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Inspect, () => service.InspectRoom(command.Input), ct);
}
