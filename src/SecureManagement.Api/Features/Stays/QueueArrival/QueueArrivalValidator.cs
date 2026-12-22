using FluentValidation;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Stays.QueueArrival;

public sealed class QueueArrivalValidator : AbstractValidator<QueueArrivalCommand>
{
    public QueueArrivalValidator()
    {
        RuleFor(x => x.Input.Data).NotNull();
        RuleFor(x => x.Input.Stamp).Must(WriteStamp.IsValid);
        RuleFor(x => x.Input.RoomId).NotEmpty();
    }
}
