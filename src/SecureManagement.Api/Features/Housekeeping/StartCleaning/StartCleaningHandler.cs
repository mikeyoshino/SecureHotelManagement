using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Housekeeping.StartCleaning;

public sealed class StartCleaningHandler(RoomWriter writer, RoomOperations service)
    : IRequestHandler<StartCleaningCommand, MutationResult>
{
    public Task<MutationResult> Handle(StartCleaningCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Work, () => service.StartCleaning(command.Input), ct);
}
