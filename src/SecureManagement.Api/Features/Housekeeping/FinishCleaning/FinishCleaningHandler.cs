using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Housekeeping.FinishCleaning;

public sealed class FinishCleaningHandler(RoomWriter writer, RoomOperations service)
    : IRequestHandler<FinishCleaningCommand, MutationResult>
{
    public Task<MutationResult> Handle(FinishCleaningCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Work, () => service.FinishCleaning(command.Input), ct);
}
