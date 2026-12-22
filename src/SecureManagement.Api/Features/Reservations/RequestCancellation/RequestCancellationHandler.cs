using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Reservations.RequestCancellation;

public sealed class RequestCancellationHandler(RoomWriter writer, FrontDesk service)
    : IRequestHandler<RequestCancellationCommand, MutationResult>
{
    public Task<MutationResult> Handle(RequestCancellationCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Guests, () => service.RequestCancellation(command.Input), ct);
}
