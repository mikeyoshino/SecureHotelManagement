using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SecureManagement.Web.Features.Rooms;
using SecureManagement.Web.Components;
using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

public class WebTests
{
    private sealed class TestKeyRepository : IXmlRepository
    {
        private readonly List<System.Xml.Linq.XElement> elements = [];
        public IReadOnlyCollection<System.Xml.Linq.XElement> GetAllElements() => elements.ToArray();
        public void StoreElement(System.Xml.Linq.XElement element, string friendlyName) => elements.Add(element);
    }

    // Keep test keys isolated from the developer's ASP.NET Core key ring.
    private sealed class WebFactory(IXmlRepository? keys = null) : WebApplicationFactory<RoomsApiClient>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("Oidc:ClientSecret", Guid.NewGuid().ToString());
            builder.ConfigureServices(services => services.Configure<KeyManagementOptions>(options =>
                options.XmlRepository = keys ?? new TestKeyRepository()));
        }
    }

    [Fact]
    public async Task Antiforgery_cookie_is_reused_after_web_restarts()
    {
        var keys = new TestKeyRepository();
        var options = new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost:7242"), HandleCookies = false
        };
        string cookie;
        await using (var first = new WebFactory(keys))
        {
            using var browser = first.CreateClient(options);
            using var home = await browser.GetAsync("/");
            home.EnsureSuccessStatusCode();
            cookie = Assert.Single(home.Headers.GetValues("Set-Cookie")).Split(';')[0];
        }

        await using var restarted = new WebFactory(keys);
        using var client = restarted.CreateClient(options);
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        using var reload = await client.GetAsync("/");
        reload.EnsureSuccessStatusCode();
        Assert.False(reload.Headers.Contains("Set-Cookie"), "Web replaced a valid antiforgery cookie after restart.");
    }

    private sealed class NoScript : Microsoft.JSInterop.IJSRuntime
    {
        public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) => throw new NotSupportedException();
        public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken ct, object?[]? args) => throw new NotSupportedException();
    }
    [Theory]
    [InlineData(true, null, "role=\"status\"")]
    [InlineData(false, "Load failed", "role=\"alert\"")]
    [InlineData(false, null, "Room form")]
    public async Task Shared_modal_only_shows_its_form_after_loading(bool loading, string? error, string expected)
    {
        var services = new ServiceCollection().AddSingleton<Microsoft.JSInterop.IJSRuntime, NoScript>();
        var html = await ComponentHtml.Render<AppModal>(new()
        {
            [nameof(AppModal.Title)] = "Add room",
            [nameof(AppModal.Loading)] = loading,
            [nameof(AppModal.LoadError)] = error,
            [nameof(AppModal.OnRetry)] = EventCallback.Factory.Create(this, () => { }),
            [nameof(AppModal.ChildContent)] = (RenderFragment)(b => b.AddContent(0, "Room form"))
        }, services);

        Assert.Contains("Add room", html);
        Assert.Contains(expected, html);
        if (loading || error != null) Assert.DoesNotContain("Room form", html);
        if (error != null)
        {
            Assert.Contains(error, html);
            Assert.Contains("ลองใหม่", html);
        }
    }

    private sealed class DiscoveryServer : HttpMessageHandler
    {
        public bool Online { get; set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (!Online) throw new HttpRequestException("discovery-connection-details");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""
                    {"issuer":"https://localhost:7241/","authorization_endpoint":"https://localhost:7241/connect/authorize"}
                    """)
            });
        }
    }

    [Fact]
    public async Task Login_can_retry_when_the_issuer_recovers_without_restarting_web()
    {
        using var discovery = new DiscoveryServer();
        await using var factory = new WebFactory()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services => services.Configure<OpenIdConnectOptions>(
                    OpenIdConnectDefaults.AuthenticationScheme, options => options.BackchannelHttpHandler = discovery));
            });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost:7242"), AllowAutoRedirect = false
        });

        using var offline = await client.GetAsync("/session/login");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, offline.StatusCode);
        Assert.True(offline.Headers.CacheControl?.NoStore);
        var page = await offline.Content.ReadAsStringAsync();
        Assert.Contains("href=\"/session/login\"", page);
        Assert.DoesNotContain("discovery-connection-details", page);

        discovery.Online = true;
        using var retry = await client.GetAsync("/session/login");
        Assert.Equal(HttpStatusCode.Redirect, retry.StatusCode);
        Assert.StartsWith("https://localhost:7241/connect/authorize?", retry.Headers.Location!.ToString());
        Assert.Contains("code_challenge_method=S256", retry.Headers.Location.Query);
    }

    [Fact]
    public async Task Logout_redirects_to_the_issuer_even_after_cookie_cleanup()
    {
        await using var factory = new WebFactory()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services => services.PostConfigure<OpenIdConnectOptions>(
                    OpenIdConnectDefaults.AuthenticationScheme, options =>
                    {
                        options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(
                            new OpenIdConnectConfiguration { EndSessionEndpoint = "https://localhost:7241/connect/logout" });
                    }));
            });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost:7242"), AllowAutoRedirect = false
        });
        using var scope = factory.Services.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Scheme = "https";
        var csrf = context.RequestServices.GetRequiredService<IAntiforgery>().GetAndStoreTokens(context);
        client.DefaultRequestHeaders.Add("Cookie", context.Response.Headers.SetCookie.First()!.Split(';')[0]);
        client.DefaultRequestHeaders.Add(csrf.HeaderName!, csrf.RequestToken);
        var response = await client.PostAsync("/session/logout", null);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("https://localhost:7241/connect/logout?", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Logout_requires_antiforgery_validation()
    {
        await using var factory = new WebFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        var response = await client.PostAsync("/session/logout", null);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private class StaleCircuit : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(
            new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity("staff"))));
    }

    [Fact]
    public async Task Missing_server_ticket_renders_a_sign_in_link_instead_of_room_data()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.JSInterop.IJSRuntime, NoScript>();
        services.AddSingleton<AuthenticationStateProvider, StaleCircuit>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<SecureManagement.Web.Authentication.SessionStore>();
        services.AddHttpClient("hotel", http => http.BaseAddress = new Uri("https://localhost:7241/"));
        services.AddSingleton<SecureManagement.Web.Authentication.SessionTokenHandler>();
        services.AddSingleton<RoomsApiClient>();
        var markup = await ComponentHtml.Render<Details>(new() { ["Id"] = Guid.NewGuid() }, services);
        Assert.Contains("Session expired. Sign in again.", markup);
        Assert.Contains("/session/login", markup);
    }
}
