using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Housekeeping.SendToCleaning;

public sealed class SendToCleaningHandler(RoomWriter writer, RoomOperations service)
    : IRequestHandler<SendToCleaningCommand, MutationResult>
{
    public Task<MutationResult> Handle(SendToCleaningCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Assign, () => service.SendToCleaning(command.Input), ct);
}
