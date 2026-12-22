// From the repository root, run: dotnet run --file scripts/StartLocal.cs
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Text.Json;

const string issuer = "https://localhost:7241/";
const string web = "https://localhost:7242/";
const string clientKey = "ClientSecret=";

if (!File.Exists("SecureManagement.slnx") || !File.Exists(".env") || !File.Exists(".local/staff.env"))
    return Error("Run from the repository root after creating local credentials with Initialize-Local.ps1 -SecretsOnly.");

var secret = File.ReadLines(".local/staff.env").FirstOrDefault(line => line.StartsWith(clientKey, StringComparison.Ordinal))?[clientKey.Length..];
if (string.IsNullOrWhiteSpace(secret)) return Error("Missing ClientSecret in .local/staff.env.");
if (IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(x => x.Port is 7241 or 7242))
    return Error("Ports 7241 and 7242 must be free. Stop the existing development hosts before launching both.");

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(3) };
Process? api = null, ui = null;
try
{
    using var database = Process.Start("docker", "compose up -d --wait postgres")!;
    await database.WaitForExitAsync(stop.Token);
    if (database.ExitCode != 0) return Error("Cannot start PostgreSQL. Check Docker Desktop and Docker access in this terminal.");

    using var cert = Process.Start("dotnet", "dev-certs https --check --trust")!;
    await cert.WaitForExitAsync(stop.Token);
    if (cert.ExitCode != 0) return Error("Run dotnet dev-certs https --trust in your development account and retry.");

    api = StartHost("Api");
    await WaitForHost(api, issuer + ".well-known/openid-configuration", true);
    ui = StartHost("Web");
    await WaitForHost(ui, web, false);
    Console.WriteLine($"Stayline is ready at {web}  Press Ctrl+C to stop both hosts.");
    await Task.WhenAny(api.WaitForExitAsync(stop.Token), ui.WaitForExitAsync(stop.Token));
    return stop.IsCancellationRequested ? 0 : Error("A host stopped. Check its output above.");
}
catch (OperationCanceledException) when (stop.IsCancellationRequested) { return 0; }
catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or JsonException)
{
    return Error(ex.Message);
}
finally
{
    foreach (var host in new[] { ui, api })
    {
        if (host is null) continue;
        try { if (!host.HasExited) host.Kill(entireProcessTree: true); }
        catch (InvalidOperationException) { } // Already exited.
        host.Dispose();
    }
}

Process StartHost(string name)
{
    var info = new ProcessStartInfo("dotnet", $"run --project src/SecureManagement.{name} --no-launch-profile");
    foreach (var key in info.Environment.Keys.ToArray())
    {
        if (key.StartsWith("ConnectionStrings__", StringComparison.OrdinalIgnoreCase) ||
            key.StartsWith("Seed__", StringComparison.OrdinalIgnoreCase) ||
            key is "POSTGRES_PASSWORD" or "MIGRATION_PASSWORD" or "IDENTITY_PASSWORD" or "HOTEL_PASSWORD" or "OBSERVER_PASSWORD" or "SM_INTEGRATION")
            info.Environment.Remove(key);
    }
    info.Environment["ASPNETCORE_ENVIRONMENT"] = info.Environment["DOTNET_ENVIRONMENT"] = "Development";
    if (name == "Web") info.Environment["Oidc__ClientSecret"] = secret;
    else if (Environment.GetEnvironmentVariable("Seed__RoomLayout") is { } layout)
        info.Environment["Seed__RoomLayout"] = layout;
    return Process.Start(info)!;
}

async Task WaitForHost(Process host, string url, bool discovery)
{
    var timer = Stopwatch.StartNew();
    while (timer.Elapsed < TimeSpan.FromMinutes(2))
    {
        stop.Token.ThrowIfCancellationRequested();
        if (host.HasExited) throw new InvalidOperationException($"Host exited before {url} was ready. Check its output above.");
        try
        {
            using var response = await http.GetAsync(url, stop.Token);
            if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Startup check failed at {url} (HTTP {(int)response.StatusCode}).");
            if (discovery)
            {
                using var document = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(stop.Token));
                var metadata = document.RootElement;
                if (!metadata.TryGetProperty("issuer", out var id) || id.GetString() != issuer ||
                    !metadata.TryGetProperty("authorization_endpoint", out var login) || login.GetString() != issuer + "connect/authorize")
                    throw new InvalidOperationException("Unexpected sign-in service on port 7241.");
            }
            return;
        }
        catch (HttpRequestException ex) when (ex.HttpRequestError == HttpRequestError.ConnectionError) { }
        catch (HttpRequestException ex) { throw new InvalidOperationException($"Cannot reach {url}. Check HTTPS trust. {ex.Message}"); }
        catch (TaskCanceledException) when (!stop.IsCancellationRequested) { }
        await Task.Delay(500, stop.Token);
    }
    throw new InvalidOperationException($"Timed out waiting for {url}.");
}

static int Error(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}
