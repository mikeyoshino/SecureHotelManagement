using FluentValidation;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.RemoveSetupItem;

public sealed class RemoveSetupItemValidator : AbstractValidator<RemoveSetupItemCommand>
{
    public RemoveSetupItemValidator()
    {
        RuleFor(x => x.Input.Data).NotNull();
        RuleFor(x => x.Input.Stamp).Must(WriteStamp.IsValid);
    }
}
