using MediatR;
using SecureManagement.SharedKernel.Authorization;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Repairs.ReportRepair;

public sealed record ReportRepairCommand(ReportRepairRequest Input) : IRequest<MutationResult>, IHotelOperation
{
    public string Permission => StaffPermissions.Board;
}
