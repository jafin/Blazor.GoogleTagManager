using Microsoft.Playwright;
using Xunit;

namespace Blazor.GoogleTagManager.SmokeTests;

[Collection("SmokeHost")]
public sealed class RenamedDataLayerSmokeTests : SmokeHostTestBase
{
    private const string CustomDataLayerName = "customLayer";

    protected override string? DataLayerName => CustomDataLayerName;

    [Fact]
    public async Task RenamedDataLayerReceivesEveryPushAndAdvertisesItselfOnTheScriptUrl()
    {
        Assert.NotNull(BaseUrl);

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });

        var page = await browser.NewPageAsync();
        await page.GotoAsync(BaseUrl, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.NetworkIdle
        });

        await page.WaitForSelectorAsync("#status");
        await page.WaitForFunctionAsync("() => window.isGTM === true");
        await page.WaitForFunctionAsync("() => window.__smokeGtmLoaded === true");

        var events = await page.EvaluateAsync<string[]>($"() => window.{CustomDataLayerName}.map(item => item.event)");
        var gtmScriptUrl = await page.EvaluateAsync<string>("() => document.querySelector('head script[src*=\"/gtm.js?id=GTM-SMOKE\"]')?.src ?? ''");
        var defaultDataLayer = await page.EvaluateAsync<string>("() => typeof window.dataLayer");

        Assert.Contains("gtm.js", events);
        Assert.Contains("pageview", events);

        // The container script must be told where to look, otherwise GTM reads nothing.
        Assert.Equal($"{BaseUrl}/gtm.js?id=GTM-SMOKE&l={CustomDataLayerName}", gtmScriptUrl);

        // Nothing should have been written to the default data-layer.
        Assert.Equal("undefined", defaultDataLayer);

        await page.WaitForFunctionAsync("() => Array.isArray(window.__smokeDataLayerAtLoad)");

        // Pre-container ordering has to survive the rename, so the stub container script sees
        // the same consent -> blocklist -> gtm.js sequence it does on the default name.
        var preContainerEntries = await page.EvaluateAsync<string[]>("() => window.__smokeDataLayerAtLoad");
        var consentPush = await page.EvaluateAsync<string[]>($"() => Array.from(window.{CustomDataLayerName}.find(item => item[0] === 'consent')).map(value => JSON.stringify(value))");
        var blocklist = await page.EvaluateAsync<string[]>($"() => window.{CustomDataLayerName}.find(item => item['gtm.blocklist'])['gtm.blocklist']");

        Assert.Equal("consent", preContainerEntries[0]);
        Assert.Equal("blocklist", preContainerEntries[1]);
        Assert.Equal("gtm.js", preContainerEntries[2]);
        Assert.Equal(["\"consent\"", "\"default\"", "{\"ad_storage\":\"denied\"}"], consentPush);
        Assert.Equal(["lcl", "cl"], blocklist);

        await page.ClickAsync("#push-event");
        await page.WaitForFunctionAsync($"() => window.{CustomDataLayerName}.some(item => item.event === 'smoke_click')");

        var updatedEvents = await page.EvaluateAsync<string[]>($"() => window.{CustomDataLayerName}.map(item => item.event)");
        Assert.Contains("smoke_click", updatedEvents);

        // Runtime pushes must keep targeting the renamed array, not fall back to the default.
        Assert.Equal("undefined", await page.EvaluateAsync<string>("() => typeof window.dataLayer"));
    }
}
