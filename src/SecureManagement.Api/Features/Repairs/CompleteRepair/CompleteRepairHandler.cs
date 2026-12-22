using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Repairs.CompleteRepair;

public sealed class CompleteRepairHandler(RoomWriter writer, RoomOperations service)
    : IRequestHandler<CompleteRepairCommand, MutationResult>
{
    public Task<MutationResult> Handle(CompleteRepairCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Repair, () => service.CompleteRepair(command.Input), ct);
}
