using MediatR;
using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Authorization;

namespace SecureManagement.Api.Features.Rooms;

public sealed record QuoteRoomsQuery(QuoteRoomsRequest Input) : IRequest<QuoteResponse>, IHotelOperation
{
    public string Permission => StaffPermissions.Guests;
}
