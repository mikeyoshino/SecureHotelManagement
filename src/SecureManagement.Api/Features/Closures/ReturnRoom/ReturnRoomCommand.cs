using MediatR;
using SecureManagement.SharedKernel.Authorization;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Closures.ReturnRoom;

public sealed record ReturnRoomCommand(ReturnRoomRequest Input) : IRequest<MutationResult>, IHotelOperation
{
    public string Permission => StaffPermissions.Board;
}
