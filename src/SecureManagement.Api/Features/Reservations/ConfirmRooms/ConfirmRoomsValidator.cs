using FluentValidation;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Reservations.ConfirmRooms;

public sealed class ConfirmRoomsValidator : AbstractValidator<ConfirmRoomsCommand>
{
    public ConfirmRoomsValidator()
    {
        RuleFor(x => x.Input.Data).NotNull();
        RuleFor(x => x.Input.Stamp).Must(WriteStamp.IsValid);
        RuleFor(x => x.Input.RoomId).NotEmpty();
    }
}
