using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.RemoveSetupItem;

public sealed class RemoveSetupItemHandler(RoomWriter writer, SetupService service)
    : IRequestHandler<RemoveSetupItemCommand, MutationResult>
{
    public Task<MutationResult> Handle(RemoveSetupItemCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Setup, () => service.RemoveSetupItem(command.Input), ct);
}
