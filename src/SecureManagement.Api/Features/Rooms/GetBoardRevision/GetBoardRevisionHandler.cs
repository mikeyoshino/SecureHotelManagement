using MediatR;
using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Authorization;

namespace SecureManagement.Api.Features.Rooms;

public sealed class GetBoardRevisionHandler(BoardReader reader) : IRequestHandler<GetBoardRevisionQuery, RevisionResponse>
{
    public Task<RevisionResponse> Handle(GetBoardRevisionQuery q, CancellationToken ct) => reader.RevisionAsync(ct);
}
