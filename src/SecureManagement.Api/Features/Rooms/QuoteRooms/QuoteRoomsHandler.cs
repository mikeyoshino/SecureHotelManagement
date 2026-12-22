using MediatR;
using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Authorization;

namespace SecureManagement.Api.Features.Rooms;

public sealed class QuoteRoomsHandler(HotelData data, FrontDesk service) : IRequestHandler<QuoteRoomsQuery, QuoteResponse>
{
    public async Task<QuoteResponse> Handle(QuoteRoomsQuery q, CancellationToken ct)
    {
        await data.LoadAsync(ct);
        return service.Quote(q.Input.RoomId, q.Input.Data);
    }
}
