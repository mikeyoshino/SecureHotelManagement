using FluentValidation;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Housekeeping.StartCleaning;

public sealed class StartCleaningValidator : AbstractValidator<StartCleaningCommand>
{
    public StartCleaningValidator()
    {
        RuleFor(x => x.Input.Data).NotNull();
        RuleFor(x => x.Input.Stamp).Must(WriteStamp.IsValid);
        RuleFor(x => x.Input.RoomId).NotEmpty();
    }
}
