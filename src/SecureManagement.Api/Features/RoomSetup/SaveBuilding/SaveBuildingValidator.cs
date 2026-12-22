using FluentValidation;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.SaveBuilding;

public sealed class SaveBuildingValidator : AbstractValidator<SaveBuildingCommand>
{
    public SaveBuildingValidator()
    {
        RuleFor(x => x.Input.Data).NotNull();
        RuleFor(x => x.Input.Stamp).Must(WriteStamp.IsValid);
    }
}
