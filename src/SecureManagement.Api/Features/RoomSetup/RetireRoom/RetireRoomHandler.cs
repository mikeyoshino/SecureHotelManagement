using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.RetireRoom;

public sealed class RetireRoomHandler(RoomWriter writer, SetupService service)
    : IRequestHandler<RetireRoomCommand, MutationResult>
{
    public Task<MutationResult> Handle(RetireRoomCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Setup, () => service.RetireRoom(command.Input), ct);
}
