using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.SavePolicy;

public sealed class SavePolicyHandler(RoomWriter writer, SetupService service)
    : IRequestHandler<SavePolicyCommand, MutationResult>
{
    public Task<MutationResult> Handle(SavePolicyCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Setup, () => service.SavePolicy(command.Input), ct);
}
