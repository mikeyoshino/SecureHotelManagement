using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.SaveBuilding;

public sealed class SaveBuildingHandler(RoomWriter writer, SetupService service)
    : IRequestHandler<SaveBuildingCommand, MutationResult>
{
    public Task<MutationResult> Handle(SaveBuildingCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Setup, () => service.SaveBuilding(command.Input), ct);
}
