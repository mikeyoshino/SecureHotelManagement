using MediatR;
using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Authorization;

namespace SecureManagement.Api.Features.Rooms;

public sealed class GetBoardHandler(BoardReader reader) : IRequestHandler<GetBoardQuery, BoardResponse>
{
    public Task<BoardResponse> Handle(GetBoardQuery q, CancellationToken ct) => reader.BoardAsync(q.Input.Filter, ct);
}
