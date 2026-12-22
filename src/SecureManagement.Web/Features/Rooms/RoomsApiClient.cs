using SecureManagement.Contracts.Rooms;
using SecureManagement.Web.Authentication;

namespace SecureManagement.Web.Features.Rooms;

public sealed partial class RoomsApiClient(SessionTokenHandler session)
{
    public Task<RoomResponse[]> ListAsync(CancellationToken ct = default) =>
        SendAsync<RoomResponse[]>(new(HttpMethod.Get, ListRoomsRequest.Route), ct);

    public Task<RoomResponse> GetAsync(Guid id, CancellationToken ct = default) =>
        SendAsync<RoomResponse>(new(HttpMethod.Get, GetRoomRequest.BuildRoute(id)), ct);

    public Task<RoomResponse> CreateAsync(CreateRoomRequest request, CancellationToken ct = default) =>
        SendAsync<RoomResponse>(new(HttpMethod.Post, CreateRoomRequest.Route) { Content = JsonContent.Create(request) }, ct);

    private async Task<T> SendAsync<T>(HttpRequestMessage request, CancellationToken ct)
    {
        using (request)
        using (var response = await session.SendAsync(request, ct))
        {
            if (!response.IsSuccessStatusCode)
            {
                string? detail=null;
                if ((int)response.StatusCode is 400 or 409)
                {
                    try { detail=(await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>(ct))?.Title; }
                    catch (Exception ex) when (ex is System.Text.Json.JsonException or NotSupportedException) { }
                }
                throw new HttpRequestException(detail??"ไม่สามารถดำเนินการได้",null,response.StatusCode);
            }
            return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new HttpRequestException("Empty response");
        }
    }
}
