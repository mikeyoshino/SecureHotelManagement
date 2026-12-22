using FluentValidation;
using SecureManagement.Rooms.Domain;

namespace SecureManagement.Rooms.Features.CreateRoom;

public sealed class CreateRoomValidator : AbstractValidator<CreateRoomCommand>
{
    public CreateRoomValidator()
    {
        RuleFor(x => x.Number).Must(value =>
        {
            var number = Room.Normalize(value);
            return number.Length is >= 1 and <= 32 && !number.Any(char.IsControl);
        }).WithMessage("Enter a room number of 1 to 32 printable characters.");
    }
}
