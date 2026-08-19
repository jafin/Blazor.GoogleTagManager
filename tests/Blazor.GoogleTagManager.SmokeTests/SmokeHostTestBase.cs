using System.Net.Sockets;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Blazor.GoogleTagManager.SmokeTests;

/// <summary>
/// Starts the smoke host on a free port, optionally with a renamed data-layer.
/// </summary>
public abstract class SmokeHostTestBase : IAsyncLifetime
{
    private SmokeHostFactory? _factory;

    protected string? BaseUrl { get; private set; }

    /// <summary>
    /// The data-layer name to configure the host with, or <c>null</c> to leave the default.
    /// </summary>
    protected abstract string? DataLayerName { get; }

    public async Task InitializeAsync()
    {
        var port = GetFreeTcpPort();
        BaseUrl = $"http://127.0.0.1:{port}";
        _factory = new SmokeHostFactory(BaseUrl, DataLayerName);
        _factory.UseKestrel(port);
        _factory.StartServer();

        try
        {
            await WaitForHostAsync($"{BaseUrl}/ready");
        }
        catch
        {
            throw new InvalidOperationException($"Smoke host failed to start at {BaseUrl}.");
        }
    }

    public Task DisposeAsync()
    {
        _factory?.Dispose();
        return Task.CompletedTask;
    }

    private static async Task WaitForHostAsync(string baseUrl)
    {
        using var httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(2)
        };

        var deadline = DateTimeOffset.UtcNow.AddSeconds(30);

        while (DateTimeOffset.UtcNow < deadline)
        {
            try
            {
                using var response = await httpClient.GetAsync(baseUrl);
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch
            {
            }

            await Task.Delay(250);
        }

        throw new TimeoutException($"Timed out waiting for smoke host at {baseUrl}.");
    }

    private static int GetFreeTcpPort()
    {
        using var listener = new TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        return ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
    }

    private sealed class SmokeHostFactory(string gtmUrl, string? dataLayerName) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("GTM_URL", gtmUrl);

            if (dataLayerName is not null)
            {
                builder.UseSetting("GTM_DATALAYER", dataLayerName);
            }
        }
    }
}

/// <summary>
/// Smoke tests each drive their own Chromium instance, so they are serialized rather than
/// run in parallel.
/// </summary>
[CollectionDefinition("SmokeHost", DisableParallelization = true)]
public sealed class SmokeHostCollection;
