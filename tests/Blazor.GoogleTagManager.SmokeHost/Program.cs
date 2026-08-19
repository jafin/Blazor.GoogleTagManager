using Blazor.GoogleTagManager;

var builder = WebApplication.CreateBuilder(args);

var dataLayerName = builder.Configuration["GTM_DATALAYER"] ?? "dataLayer";

builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();
builder.Services.AddGoogleTagManager(options =>
{
    options.GtmId = "GTM-SMOKE";
    options.Url = builder.Configuration["GTM_URL"] ?? "http://127.0.0.1:5517";
    options.DataLayerName = dataLayerName;
    options.InitialDataLayer["gtm.blocklist"] = new[] { "lcl", "cl" };
    options.ConsentDefaults["ad_storage"] = "denied";
});

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();

app.MapGet("/ready", () => Results.Ok(new { status = "ready" }));

// The stub container script records what the data-layer already contained when it executed,
// which is what proves the pre-container pushes landed before gtm.js could read them.
app.MapGet("/gtm.js", () => Results.Text(
    "window.__smokeGtmLoaded = true; window.__smokeDataLayerAtLoad = (window['" + dataLayerName + "'] || []).map(function (item) { if (item['gtm.blocklist']) { return 'blocklist'; } if (item[0] === 'consent') { return 'consent'; } return item.event || 'unknown'; });",
    "application/javascript"));

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();

public partial class Program;
