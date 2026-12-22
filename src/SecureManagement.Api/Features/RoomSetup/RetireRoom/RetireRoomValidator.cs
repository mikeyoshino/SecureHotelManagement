using FluentValidation;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.RoomSetup.RetireRoom;

public sealed class RetireRoomValidator : AbstractValidator<RetireRoomCommand>
{
    public RetireRoomValidator()
    {
        RuleFor(x => x.Input.Data).NotNull();
        RuleFor(x => x.Input.Stamp).Must(WriteStamp.IsValid);
    }
}
