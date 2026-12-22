using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.SaveRoom;

public sealed class SaveRoomHandler(RoomWriter writer, SetupService service)
    : IRequestHandler<SaveRoomCommand, MutationResult>
{
    public Task<MutationResult> Handle(SaveRoomCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Setup, () => service.SaveRoom(command.Input), ct);
}
