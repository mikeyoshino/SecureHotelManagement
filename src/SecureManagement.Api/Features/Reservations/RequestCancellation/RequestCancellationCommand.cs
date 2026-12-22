using MediatR;
using SecureManagement.SharedKernel.Authorization;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Reservations.RequestCancellation;

public sealed record RequestCancellationCommand(RequestCancellationRequest Input) : IRequest<MutationResult>, IHotelOperation
{
    public string Permission => StaffPermissions.Board;
}
