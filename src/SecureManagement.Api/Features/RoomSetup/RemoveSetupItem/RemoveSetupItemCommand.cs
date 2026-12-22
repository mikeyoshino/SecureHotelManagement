using MediatR;
using SecureManagement.SharedKernel.Authorization;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.RemoveSetupItem;

public sealed record RemoveSetupItemCommand(RemoveSetupItemRequest Input) : IRequest<MutationResult>, IHotelOperation
{
    public string Permission => StaffPermissions.Board;
}
