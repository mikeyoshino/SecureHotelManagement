using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;
using SecureManagement.Identity;

internal sealed record SignIn(HttpClient Client, string Token, string IdToken) : IDisposable
{
    public void Dispose() => Client.Dispose();

    public static string Secret(string key) => Environment.GetEnvironmentVariable(key)
        ?? throw new InvalidOperationException("Run Test-Local.ps1.");

    public static async Task<SignIn> As(string name)
    {
        var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            { BaseAddress = new Uri(IdentityModule.Issuer) };
        var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var challenge = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var redirect = IdentityModule.Web + "signin-oidc";
        var authorize = "connect/authorize?response_type=code&scope=openid%20hotel-api&client_id=" +
            IdentityModule.ClientId + "&redirect_uri=" + Uri.EscapeDataString(redirect) +
            "&code_challenge_method=S256&code_challenge=" + challenge;
        var login = (await client.GetAsync(authorize)).Headers.Location!;
        var html = await client.GetStringAsync(login);
        var csrf = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        var signedIn = await client.PostAsync(login, new FormUrlEncodedContent(new Dictionary<string,string>
        {
            ["username"] = name, ["password"] = Secret("Seed__" + name),
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(csrf), ["returnUrl"] = "/" + authorize
        }));
        Assert.Equal(HttpStatusCode.Redirect, signedIn.StatusCode);
        var callback = (await client.GetAsync(authorize)).Headers.Location!;
        var code = QueryHelpers.ParseQuery(callback.Query)["code"].Single()!;
        var response = await client.PostAsync("connect/token", new FormUrlEncodedContent(new Dictionary<string,string>
        {
            ["grant_type"] = "authorization_code", ["code"] = code, ["code_verifier"] = verifier,
            ["client_id"] = IdentityModule.ClientId, ["client_secret"] = Secret("Oidc__ClientSecret"),
            ["redirect_uri"] = redirect
        }));
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var token = json.RootElement.GetProperty("access_token").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return new SignIn(client, token, json.RootElement.GetProperty("id_token").GetString()!);
    }
}
