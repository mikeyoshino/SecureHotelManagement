using FluentValidation;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.SaveRoomType;

public sealed class SaveRoomTypeValidator : AbstractValidator<SaveRoomTypeCommand>
{
    public SaveRoomTypeValidator()
    {
        RuleFor(x => x.Input.Data).NotNull();
        RuleFor(x => x.Input.Stamp).Must(WriteStamp.IsValid);
    }
}
