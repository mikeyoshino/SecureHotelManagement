using FluentValidation;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Housekeeping.SendToCleaning;

public sealed class SendToCleaningValidator : AbstractValidator<SendToCleaningCommand>
{
    public SendToCleaningValidator()
    {
        RuleFor(x => x.Input.Data).NotNull();
        RuleFor(x => x.Input.Stamp).Must(WriteStamp.IsValid);
        RuleFor(x => x.Input.RoomId).NotEmpty();
    }
}
