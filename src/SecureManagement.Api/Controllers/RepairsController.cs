using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureManagement.Contracts.Rooms;

namespace SecureManagement.Api.Controllers;

[ApiController, Authorize(Policy = StaffPermissions.Board)]
public sealed class RepairsController(ISender sender) : ControllerBase
{
    [HttpPost(ReportRepairRequest.Route)]
    public Task<MutationResult> ReportRepair([FromBody] ReportRepairRequest input, CancellationToken ct) =>
        sender.Send(new Features.Repairs.ReportRepair.ReportRepairCommand(input), ct);

    [HttpPost(CompleteRepairRequest.Route)]
    public Task<MutationResult> CompleteRepair([FromBody] CompleteRepairRequest input, CancellationToken ct) =>
        sender.Send(new Features.Repairs.CompleteRepair.CompleteRepairCommand(input), ct);
}
