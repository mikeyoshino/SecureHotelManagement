using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Closures.ReturnRoom;

public sealed class ReturnRoomHandler(RoomWriter writer, RoomOperations service)
    : IRequestHandler<ReturnRoomCommand, MutationResult>
{
    public Task<MutationResult> Handle(ReturnRoomCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Repair, () => service.ReturnRoom(command.Input), ct);
}
