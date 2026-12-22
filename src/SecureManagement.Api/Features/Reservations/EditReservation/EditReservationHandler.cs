using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Reservations.EditReservation;

public sealed class EditReservationHandler(RoomWriter writer, FrontDesk service)
    : IRequestHandler<EditReservationCommand, MutationResult>
{
    public Task<MutationResult> Handle(EditReservationCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Guests, () => service.EditReservation(command.Input), ct);
}
