using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.SaveAmenity;

public sealed class SaveAmenityHandler(RoomWriter writer, SetupService service)
    : IRequestHandler<SaveAmenityCommand, MutationResult>
{
    public Task<MutationResult> Handle(SaveAmenityCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Setup, () => service.SaveAmenity(command.Input), ct);
}
