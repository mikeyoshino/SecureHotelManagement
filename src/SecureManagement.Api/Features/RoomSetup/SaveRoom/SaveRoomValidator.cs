using FluentValidation;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.SaveRoom;

public sealed class SaveRoomValidator : AbstractValidator<SaveRoomCommand>
{
    public SaveRoomValidator()
    {
        RuleFor(x => x.Input.Data).NotNull();
        RuleFor(x => x.Input.Stamp).Must(WriteStamp.IsValid);
    }
}
