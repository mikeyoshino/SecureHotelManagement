using FluentValidation;
using SecureManagement.Contracts.Rooms;
namespace SecureManagement.Api.Features.Repairs.CompleteRepair;

public sealed class CompleteRepairValidator : AbstractValidator<CompleteRepairCommand>
{
    public CompleteRepairValidator()
    {
        RuleFor(x => x.Input.Data).NotNull();
        RuleFor(x => x.Input.Stamp).Must(WriteStamp.IsValid);
        RuleFor(x => x.Input.RoomId).NotEmpty();
    }
}
