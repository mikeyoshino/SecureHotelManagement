using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.SaveRoomType;

public sealed class SaveRoomTypeHandler(RoomWriter writer, SetupService service)
    : IRequestHandler<SaveRoomTypeCommand, MutationResult>
{
    public Task<MutationResult> Handle(SaveRoomTypeCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Setup, () => service.SaveRoomType(command.Input), ct);
}
