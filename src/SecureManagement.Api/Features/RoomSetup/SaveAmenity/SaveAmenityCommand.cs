using MediatR;
using SecureManagement.SharedKernel.Authorization;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.SaveAmenity;

public sealed record SaveAmenityCommand(SaveAmenityRequest Input) : IRequest<MutationResult>, IHotelOperation
{
    public string Permission => StaffPermissions.Board;
}
