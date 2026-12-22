using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Npgsql;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Identity;

public class RoomsApiTests
{
    private const string Route = CreateRoomRequest.Route;

    [DatabaseFact]
    public async Task Creation_is_atomic_and_scoped_to_one_hotel()
    {
        using var a = await SignIn.As("ManagerA");
        using var b = await SignIn.As("ManagerB");
        using var viewer = await SignIn.As("Viewer");
        var number = Guid.NewGuid().ToString("N")[..16];
        var input = new CreateRoomRequest(number);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.Client.PostAsJsonAsync(Route, input)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.Client.PostAsJsonAsync(Route, new CreateRoomRequest(" "))).StatusCode);
        var results = await Task.WhenAll(a.Client.PostAsJsonAsync(Route, input),
            a.Client.PostAsJsonAsync(Route, new CreateRoomRequest(" " + number.ToUpperInvariant() + " ")));
        Assert.Equal(new[] {201,409}, results.Select(r => (int)r.StatusCode).Order());
        var created = results.Single(r => r.IsSuccessStatusCode);
        var room = await created.Content.ReadFromJsonAsync<RoomResponse>();
        Assert.NotNull(room);
        var detail = created.Headers.Location!;
        Assert.Equal(room, await a.Client.GetFromJsonAsync<RoomResponse>(detail));
        b.Client.DefaultRequestHeaders.Add("X-Tenant-Id","22f7cb85-c2a5-47a3-8044-f0085bd6ab31");
        Assert.Equal(HttpStatusCode.NotFound, (await b.Client.GetAsync(detail)).StatusCode);
        Assert.DoesNotContain((await b.Client.GetFromJsonAsync<RoomResponse[]>(Route))!, r => r.Id == room.Id);
        Assert.Equal(HttpStatusCode.Created, (await b.Client.PostAsJsonAsync(Route, input)).StatusCode);
        await using var check = new NpgsqlConnection(DatabaseFact.Connection("AuditTest"));
        await check.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            SELECT row_to_json(a)::text FROM rooms.audit a WHERE "Resource" = @resource
            """, check);
        cmd.Parameters.AddWithValue("resource", room.Id);
        await using var rows = await cmd.ExecuteReaderAsync();
        Assert.True(await rows.ReadAsync());
        var entry = rows.GetString(0);
        Assert.Contains("Rooms.Create", entry);
        Assert.DoesNotContain(number, entry, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(a.Token, entry);
        Assert.False(await rows.ReadAsync());
    }

    [DatabaseFact]
    public async Task Existing_token_loses_access_on_membership_change_and_revocation()
    {
        using var viewer = await SignIn.As("Viewer");
        var client = viewer.Client;
        client.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Route)).StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", viewer.IdToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Route)).StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", viewer.Token);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Route)).StatusCode);
        await using var db = new NpgsqlConnection(DatabaseFact.Connection("Identity"));
        await db.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            UPDATE auth."Memberships" SET "Active" = @active
            WHERE "UserId" = (SELECT "Id" FROM auth."AspNetUsers" WHERE "UserName" = 'Viewer')
            """, db);
        cmd.Parameters.AddWithValue("active", false);
        try
        {
            Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Route)).StatusCode);
        }
        finally
        {
            cmd.Parameters["active"].Value = true;
            await cmd.ExecuteNonQueryAsync();
        }
        using var backchannel = new HttpClient { BaseAddress = new Uri(IdentityModule.Issuer) };
        var result = await backchannel.PostAsync("connect/revoke", new FormUrlEncodedContent(new Dictionary<string,string>
        {
            ["token"] = viewer.Token, ["client_id"] = IdentityModule.ClientId,
            ["client_secret"] = SignIn.Secret("Oidc__ClientSecret")
        }));
        result.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Route)).StatusCode);
    }
}
