using Microsoft.AspNetCore.Components.Authorization;
using System.Net;
using System.Net.Http.Headers;

namespace SecureManagement.Web.Authentication;

// Resolve authentication per call from the circuit, outside HttpClientFactory's handler pool.
public sealed class SessionTokenHandler(AuthenticationStateProvider state, SessionStore sessions, IHttpClientFactory clients)
{
    public async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        using var http = clients.CreateClient("hotel");
        var target = new Uri(http.BaseAddress!, request.RequestUri!);
        if (!http.BaseAddress!.IsBaseOf(target) || target.UserInfo.Length > 0)
            throw new InvalidOperationException("Unexpected API destination");
        var token = await sessions.AccessTokenAsync((await state.GetAuthenticationStateAsync()).User);
        if (token is null) return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await http.SendAsync(request, ct);
    }
}
