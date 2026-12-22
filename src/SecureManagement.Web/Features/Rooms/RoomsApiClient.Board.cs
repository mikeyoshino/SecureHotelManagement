using Microsoft.AspNetCore.WebUtilities;
using SecureManagement.Contracts.Rooms;

namespace SecureManagement.Web.Features.Rooms;

public sealed partial class RoomsApiClient
{
    public Task<BoardResponse> BoardAsync(BoardFilter filter, CancellationToken ct = default) =>
        SendAsync<BoardResponse>(new(HttpMethod.Get, QueryHelpers.AddQueryString(GetBoardRequest.Route,
            new Dictionary<string, string?>
            {
                ["Search"] = filter.Search,
                ["Floor"] = filter.Floor?.ToString(),
                ["Building"] = filter.Building?.ToString(),
                ["Status"] = filter.Status,
                ["Queue"] = filter.Queue,
                ["Page"] = filter.Page.ToString(),
                ["Tiles"] = filter.Tiles.ToString()
            })), ct);
    public Task<RoomDrawer> DrawerAsync(Guid id, CancellationToken ct = default) =>
        SendAsync<RoomDrawer>(new(HttpMethod.Get, GetBoardRoomRequest.BuildRoute(id)), ct);
    public Task<SetupResponse> SetupAsync(CancellationToken ct = default) =>
        SendAsync<SetupResponse>(new(HttpMethod.Get, GetSetupRequest.Route), ct);
    public Task<RevisionResponse> RevisionAsync(CancellationToken ct = default) =>
        SendAsync<RevisionResponse>(new(HttpMethod.Get, GetBoardRevisionRequest.Route), ct);
    public Task<QuoteResponse> QuoteAsync(QuoteRoomsRequest request, CancellationToken ct = default) =>
        PostAsync<QuoteResponse>(QuoteRoomsRequest.Route, request, ct);
}
