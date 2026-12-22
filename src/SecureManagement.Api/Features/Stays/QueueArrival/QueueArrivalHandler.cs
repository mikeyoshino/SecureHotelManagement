using MediatR;
using SecureManagement.Api.Features.Rooms;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Stays.QueueArrival;

public sealed class QueueArrivalHandler(RoomWriter writer, FrontDesk service)
    : IRequestHandler<QueueArrivalCommand, MutationResult>
{
    public Task<MutationResult> Handle(QueueArrivalCommand command, CancellationToken ct) =>
        writer.ExecuteAsync(command.Input, StaffPermissions.Guests, () => service.QueueArrival(command.Input), ct);
}
