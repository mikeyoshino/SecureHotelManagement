using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.SaveFloor;

public sealed class SaveFloorHandler(RoomWriter writer, SetupService service)
    : IRequestHandler<SaveFloorCommand, MutationResult>
{
    public Task<MutationResult> Handle(SaveFloorCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Setup, () => service.SaveFloor(command.Input), ct);
}
