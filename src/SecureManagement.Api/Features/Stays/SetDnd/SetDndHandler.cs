using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Stays.SetDnd;

public sealed class SetDndHandler(RoomWriter writer, FrontDesk service)
    : IRequestHandler<SetDndCommand, MutationResult>
{
    public Task<MutationResult> Handle(SetDndCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Guests, () => service.SetDnd(command.Input), ct);
}
