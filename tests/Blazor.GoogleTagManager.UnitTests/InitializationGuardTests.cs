using Microsoft.Extensions.Options;
using Xunit;
using Gtm = Blazor.GoogleTagManager.GoogleTagManager;

namespace Blazor.GoogleTagManager.UnitTests;

/// <summary>
/// Covers the option guards in <see cref="Gtm.InitializeAsync"/>. They are validated lazily on
/// first initialization rather than at registration, so these tests drive them through the
/// public API instead of calling the validation helper directly.
/// </summary>
public class InitializationGuardTests
{
    private static (Gtm GoogleTagManager, RecordingInterop Interop) CreateSubject(Action<GoogleTagManagerOptions> configure)
    {
        var options = new GoogleTagManagerOptions { GtmId = "GTM-XXXXXXX" };
        configure(options);

        var interop = new RecordingInterop();
        var googleTagManager = new Gtm(Options.Create(options), new TestNavigationManager(), interop);

        return (googleTagManager, interop);
    }

    [Theory]
    [InlineData("my-layer")]     // hyphen
    [InlineData("my.layer")]     // property path
    [InlineData("my layer")]     // space
    [InlineData("my/layer")]     // path separator, would also corrupt the l= parameter
    [InlineData("1layer")]       // leading digit
    [InlineData("9")]            // digit only
    [InlineData("layer!")]       // punctuation
    [InlineData("café")]         // non-ASCII, legal in JS but not worth the URL round-trip
    [InlineData("data\"Layer")]  // quote
    public async Task InvalidDataLayerNameThrows(string dataLayerName)
    {
        var (googleTagManager, interop) = CreateSubject(options => options.DataLayerName = dataLayerName);

        var exception = await Assert.ThrowsAsync<ArgumentException>(googleTagManager.InitializeAsync);

        Assert.Equal("DataLayerName", exception.ParamName);
        Assert.Contains("not a valid JavaScript identifier", exception.Message);

        // The guard must run before anything reaches the browser.
        Assert.Equal(0, interop.InitializeCallCount);
        Assert.False(googleTagManager.IsInitialized);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public async Task EmptyDataLayerNameThrowsWithItsOwnMessage(string? dataLayerName)
    {
        var (googleTagManager, interop) = CreateSubject(options => options.DataLayerName = dataLayerName!);

        var exception = await Assert.ThrowsAsync<ArgumentException>(googleTagManager.InitializeAsync);

        Assert.Equal("DataLayerName", exception.ParamName);
        Assert.Contains("cannot be empty", exception.Message);
        Assert.Equal(0, interop.InitializeCallCount);
    }

    [Theory]
    [InlineData("dataLayer")]
    [InlineData("customLayer")]
    [InlineData("_private")]
    [InlineData("$dollar")]
    [InlineData("a1b2")]
    [InlineData("L")]
    [InlineData("layer_2$")]
    public async Task ValidDataLayerNameReachesTheInteropLayer(string dataLayerName)
    {
        var (googleTagManager, interop) = CreateSubject(options => options.DataLayerName = dataLayerName);

        await googleTagManager.InitializeAsync();

        Assert.Equal(1, interop.InitializeCallCount);
        Assert.Equal(dataLayerName, interop.InitializationOptions?.DataLayerName);
        Assert.True(googleTagManager.IsInitialized);
    }

    [Fact]
    public async Task DefaultOptionsUseTheGtmDefaultName()
    {
        var (googleTagManager, interop) = CreateSubject(_ => { });

        await googleTagManager.InitializeAsync();

        Assert.Equal("dataLayer", interop.InitializationOptions?.DataLayerName);
    }

    [Fact]
    public async Task NameCollidingWithAWindowMemberIsAcceptedByTheGuard()
    {
        // 'status' is a valid identifier, so the C# guard lets it through deliberately; the
        // collision is caught at runtime by the Array.isArray check in GoogleTagManager.ts.
        var (googleTagManager, interop) = CreateSubject(options => options.DataLayerName = "status");

        await googleTagManager.InitializeAsync();

        Assert.Equal("status", interop.InitializationOptions?.DataLayerName);
    }

    [Fact]
    public async Task EmptyUrlStillThrows()
    {
        var (googleTagManager, _) = CreateSubject(options => options.Url = string.Empty);

        var exception = await Assert.ThrowsAsync<ArgumentException>(googleTagManager.InitializeAsync);

        Assert.Equal("Url", exception.ParamName);
    }

    [Fact]
    public async Task EmptyGtmIdStillThrows()
    {
        var (googleTagManager, _) = CreateSubject(options => options.GtmId = string.Empty);

        var exception = await Assert.ThrowsAsync<ArgumentException>(googleTagManager.InitializeAsync);

        Assert.Equal("GtmId", exception.ParamName);
    }
}
