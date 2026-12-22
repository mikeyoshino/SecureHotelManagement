using MediatR;
using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Authorization;

namespace SecureManagement.Rooms.Features.CreateRoom;

public sealed record CreateRoomCommand(string Number) : IRequest<RoomResponse>, IAuditedWrite<RoomResponse>
{
    public Guid ResourceId(RoomResponse result) => result.Id;
    public string Permission => RoomPermissions.Create;
}
