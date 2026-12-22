using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Repairs.ReportRepair;

public sealed class ReportRepairHandler(RoomWriter writer, RoomOperations service)
    : IRequestHandler<ReportRepairCommand, MutationResult>
{
    public Task<MutationResult> Handle(ReportRepairCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Report, () => service.ReportRepair(command.Input), ct);
}
