using FluentValidation;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Housekeeping.FinishCleaning;

public sealed class FinishCleaningValidator : AbstractValidator<FinishCleaningCommand>
{
    public FinishCleaningValidator()
    {
        RuleFor(x => x.Input.Data).NotNull();
        RuleFor(x => x.Input.Stamp).Must(WriteStamp.IsValid);
        RuleFor(x => x.Input.RoomId).NotEmpty();
    }
}
