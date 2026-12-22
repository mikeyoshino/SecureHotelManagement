using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Housekeeping.AssignWorker;

public sealed class AssignWorkerHandler(RoomWriter writer, RoomOperations service)
    : IRequestHandler<AssignWorkerCommand, MutationResult>
{
    public Task<MutationResult> Handle(AssignWorkerCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Assign, () => service.AssignWorker(command.Input), ct);
}
