using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Stays.CheckIn;

public sealed class CheckInHandler(RoomWriter writer, FrontDesk service)
    : IRequestHandler<CheckInCommand, MutationResult>
{
    public Task<MutationResult> Handle(CheckInCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Guests, () => service.CheckIn(command.Input), ct);
}
