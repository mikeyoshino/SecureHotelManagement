using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Stays.CheckOut;

public sealed class CheckOutHandler(RoomWriter writer, FrontDesk service)
    : IRequestHandler<CheckOutCommand, MutationResult>
{
    public Task<MutationResult> Handle(CheckOutCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Guests, () => service.CheckOut(command.Input), ct);
}
