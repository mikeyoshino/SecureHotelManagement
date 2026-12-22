using FluentValidation;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.SavePolicy;

public sealed class SavePolicyValidator : AbstractValidator<SavePolicyCommand>
{
    public SavePolicyValidator()
    {
        RuleFor(x => x.Input.Data).NotNull();
        RuleFor(x => x.Input.Stamp).Must(WriteStamp.IsValid);
    }
}
