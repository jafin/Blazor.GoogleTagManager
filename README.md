# ![google tag manager logo](https://i.imgur.com/IOdiEbN.png) Blazor.GoogleTagManager
[![Nuget](https://img.shields.io/nuget/v/Blazor.GoogleTagManager?color=ff4081&logo=nuget)](https://www.nuget.org/packages/Blazor.GoogleTagManager/)
[![Nuget](https://img.shields.io/nuget/dt/Blazor.GoogleTagManager?color=ff4081&label=nuget%20downloads&logo=nuget)](https://www.nuget.org/packages/Blazor.GoogleTagManager/)
[![GitHub](https://img.shields.io/github/license/ScarletKuro/Blazor.GoogleTagManager?color=594ae2&logo=github)](https://github.com/ScarletKuro/Blazor.GoogleTagManager/blob/main/LICENSE)

This is a fork of [Havit.Blazor.GoogleTagManager](https://github.com/havit/Havit.Blazor/tree/master/Havit.Blazor.GoogleTagManager) but without Havit.Core, since for Blazor WASM every byte counts.
This library is trim friendly.

## 🎉 Release Notes
### [Changelog](https://github.com/ScarletKuro/Blazor.GoogleTagManager/blob/main/CHANGELOG.md)

## 🚀Getting Started
### Register Services
Blazor ServerSide or WASM
```CSharp
builder.Services.AddGoogleTagManager(options =>
{
      options.GtmId = "GTM-XXXXXXX";
});
```

### Add Imports
After the package is added, you need to add the following in your **_Imports.razor**
```CSharp
@using Blazor.GoogleTagManager;
```

### Add Components
Add the following component to your **MainLayout.razor**
```HTML
<GoogleTagManagerPageViewTracker />
```
**NB!** There is no need to add `_content/Blazor.GoogleTagManager/GoogleTagManager.js` in indedx.html / _Host.cshtml, the script is imported automatically. 

## 📜Sample Usage
For general use case, please refer to [google tutorials](https://support.google.com/tagmanager/answer/6103696?hl=en) or any other learning materials.

### Manual push
Only if you need to trigger custom events from the code.

In the razor component
```CSharp
@inject IGoogleTagManager GoogleTagManager;

<button @onclick="OnButtonClick">Click</button>

@code {
  private async Task OnButtonClick(){
      await GoogleTagManager.PushAsync(new { @event = "button_click_sample_event" });
  }
}
```

## ⚙️Additional Settings
### Attributes
You can add attributes, this can be useful for cookie consent
```CSharp
builder.Services.AddGoogleTagManager(options =>
{
      options.GtmId = "GTM-XXXXXXX";
      options.Attributes = new Dictionary<string, string>
      {
            { "data-consent-category", "google" }
      };
});
```
then in your script you will see following
```HTML
<script async src="https://www.googletagmanager.com/gtm.js?id=GTM-XXXXXXX" data-consent-category="google"></script>
```
Other useful links for consent settings: [link1](https://support.google.com/tagmanager/answer/10718549) [link2](https://developers.google.com/tag-platform/tag-manager/templates/consent-apis)
### Query Parameters
You can add query parameters to the Google Tag Manager script URL. This is useful for environment-specific values such as `gtm_auth` and `gtm_preview`.
```CSharp
builder.Services.AddGoogleTagManager(options =>
{
      options.GtmId = "GTM-XXXXXXX";
      options.QueryParameters = new Dictionary<string, string>
      {
            { "gtm_auth", "example-auth-token" },
            { "gtm_preview", "env-3" }
      };
});
```
then in your script you will see following
```HTML
<script async src="https://www.googletagmanager.com/gtm.js?id=GTM-XXXXXXX&gtm_auth=example-auth-token&gtm_preview=env-3"></script>
```
Use `Attributes` for HTML attributes on the `<script>` tag and `QueryParameters` for values that must be appended to the GTM request URL.
### Rename the dataLayer
Google Tag Manager lets you [rename](https://developers.google.com/tag-platform/tag-manager/web/datalayer#rename_the_data_layer) the data-layer object. This is useful when the page already owns a `dataLayer` global, for example another analytics vendor, a CMS, or a second container.
```CSharp
builder.Services.AddGoogleTagManager(options =>
{
      options.GtmId = "GTM-XXXXXXX";
      options.DataLayerName = "customLayer";
});
```
then in your script you will see following
```HTML
<script async src="https://www.googletagmanager.com/gtm.js?id=GTM-XXXXXXX&l=customLayer"></script>
```
Every write targets the renamed object, including `PushAsync`/`PushEventAsync`, page-view tracking, `InitialDataLayer` and `ConsentDefaults`. The array is available as `window.customLayer`, and `window.dataLayer` is never created.

**⚠️NB!** The Google Tag Manager container must be configured for the same name, otherwise it collects nothing.

**⚠️NB!** The name must be a valid JavaScript identifier: letters, digits, `_` and `$`, not starting with a digit. Anything else throws an `ArgumentException` on the first push. Avoid names that collide with built-in `window` members such as `name`, `status`, `top` or `length` — those are rejected at runtime with a clear error rather than failing obscurely.

**⚠️NB!** Anything that reads `window.dataLayer` directly will not see a renamed data-layer. That includes separate `gtag.js` snippets, consent platforms, Tag Assistant and browser extensions.
### Initial dataLayer
Some Google Tag Manager settings are only read while the container boots, so they must already be in the `dataLayer` before `gtm.js` is requested. `InitialDataLayer` is pushed as a single object right before the script tag is appended, which is where GTM expects it.

The most common case is restricting which tags, triggers and variables the container may run via [gtm.blocklist / gtm.allowlist](https://developers.google.com/tag-platform/tag-manager/web/restrict):
```CSharp
builder.Services.AddGoogleTagManager(options =>
{
      options.GtmId = "GTM-XXXXXXX";
      options.InitialDataLayer = new Dictionary<string, object?>
      {
            { "gtm.blocklist", new[] { "lcl", "cl" } }
      };
});
```
which is equivalent to writing the following by hand before the container snippet
```JavaScript
window.dataLayer = window.dataLayer || [];
window.dataLayer.push({ 'gtm.blocklist': ['lcl', 'cl'] });
```
Values are serialized as regular JSON, so nested arrays and objects work as expected. Anything already present on the data-layer is preserved, so this composes with values you seed from `index.html` or `App.razor` — provided those seeds target the same array. If you also set `DataLayerName`, seed `window.<yourName>` rather than `window.dataLayer`.

**⚠️NB!** Use `InitialDataLayer` only for values GTM reads at container start-up. Regular events belong in `PushAsync`/`PushEventAsync`.

**⚠️NB!** `InitialDataLayer` and `ConsentDefaults` are typed as `Dictionary<string, object?>`, so their values are serialized by their runtime type through reflection. Stick to primitives, strings, arrays and dictionaries. A custom type placed in either of them can be serialized as `{}` in an application published with `PublishTrimmed`, and neither the trim analyzer nor the runtime reports it.

**⚠️NB!** With `ImportJsAutomatically = false` both options arrive as `options.initialDataLayer` and `options.consentDefaults` on the object passed to your own global `initialize`, so a bootstrap script written for 4.x ignores them until it is updated. See the *Limitations / Not Supported Scenarios* section for the full contract.
### Consent Defaults
`ConsentDefaults` sets the [default consent state](https://developers.google.com/tag-platform/security/guides/consent) before the container loads. It is emitted as `gtag('consent', 'default', ...)`, ahead of `InitialDataLayer` and the `gtm.js` event:
```CSharp
builder.Services.AddGoogleTagManager(options =>
{
      options.GtmId = "GTM-XXXXXXX";
      options.ConsentDefaults = new Dictionary<string, object?>
      {
            { "ad_storage", "denied" },
            { "analytics_storage", "denied" },
            { "wait_for_update", 500 }
      };
});
```

**⚠️NB!** Only one `gtag('consent', 'default', ...)` call is emitted. Region-specific defaults, which need several calls, still require your own bootstrap script via `ImportJsAutomatically = false`. In that mode this option is only honoured if your global `initialize` declares the `consentDefaults` parameter, otherwise it is silently ignored.
### Consent Updates
`ConsentDefaults` only covers the state *before* the visitor answers your cookie banner. Once they make a choice, call `UpdateConsentAsync`, which emits `gtag('consent', 'update', ...)`:
```CSharp
@inject IGoogleTagManager GoogleTagManager

@code {
      private async Task AcceptAllAsync()
      {
            await GoogleTagManager.UpdateConsentAsync(new Dictionary<string, object?>
            {
                  { "ad_storage", "granted" },
                  { "analytics_storage", "granted" }
            });
      }
}
```
Only the keys you pass are changed, anything you omit keeps its current state.

`PushAsync` cannot be used for this. GTM's consent API only reads the array-like `arguments` entry that `gtag()` pushes, while `PushAsync` serializes a plain object which the container ignores.

Like the `Push` methods, `UpdateConsentAsync` initializes GTM when it has not been initialized yet, and does nothing while tracking is disabled via `DisableTracking()`.

**⚠️NB!** With `ImportJsAutomatically = false` the library calls a global `updateConsent(consentSettings, debugToConsole)` function, the same way it calls your global `initialize` and `push`. Your own bootstrap script has to define it, otherwise the call fails.
### Debug to console
You can enable debugging to the browser console. This helps to see whatever the library is initialized properly.

Keep in mind that this will only output the events that is done by this library, it will not show the triggers that were configured in the [Google Tag Manager Dashboard](https://tagmanager.google.com/). For the rest, please, use this [debug](#debugging-your-google-tag-manager) section.
```CSharp
builder.Services.AddGoogleTagManager(options =>
{
      options.GtmId = "GTM-XXXXXXX";
      options.DebugToConsole = true;
});
```
Example output
```
[GTM]: Configured with GtmId = GTM-XXXXXXX
[GTM]:{"pageUrl":"https://localhost:5001/","event":"virtualPageView"}
[GTM]:{"isNavigationIntercepted":"True","pageUrl":"https://localhost:5001/counter","event":"virtualPageView","gtm.uniqueEventId":14}
[GTM]:{"event":"button_click_sample_event","gtm.uniqueEventId":16}
[GTM]:{"event":"button_click_sample_event","gtm.uniqueEventId":17}
```
**⚠️NB!** Do not use this option in production.

## 📢Troubleshooting
If nothing happens, even a simple `pageview` event, and you are sure you configured the library and Google Tag Manager correctly, then check if adblocker/firewall doesn't block the Google Tag Manager script. For example, AdGuard by default can remove tracking scripts.

Try to use [console](#debug-to-console) and other [tools](#debugging-your-google-tag-manager) to make sure that the script(`https://www.googletagmanager.com/gtm.js?id=GTM-XXXXXXX`) is present on the page and that you have access to dataLayer object.

### Debugging your Google Tag Manager
There is [debug](https://support.google.com/tagmanager/answer/6107056?hl=en) / [tag assistant](https://tagassistant.google.com/) feature for Google Tag Manager that will always help you to debug your triggers and show that your GTM is hooked up properly.

## 📌Limitations / Not Supported Scenarios
There is no support for the [Content Security Policy](https://developers.google.com/tag-platform/tag-manager/web/csp) out of the box, as that would require additional JavaScript modification.

However, starting from version **3.0.0**, you can disable automatic script import by setting `ImportJsAutomatically = false` via `GoogleTagManagerOptions`:
```CSharp
builder.Services.AddGoogleTagManager(options => { options.GtmId = "GTM-XXXXXXX"; options.ImportJsAutomatically = false; });
```
And manually import your own script using a `<script>` tag in `index.html` or `App.razor`. This allows you to add a nonce for CSP and handle other bootstrap customizations that are outside the built-in URL and attribute options.

In this mode the library calls global functions instead of the bundled module, so your script has to define all of them. `initialize` takes a single options object, the rest take positional arguments:
```JavaScript
window.initialize = function (options) {
    // options.url, options.gtmId, options.attributes, options.debugToConsole,
    // options.queryParameters, options.initialDataLayer, options.consentDefaults, options.dataLayerName
};
window.updateConsent = function (consentSettings, debugToConsole) { };
window.push = function (data, debugToConsole) { };
window.pushEvent = function (eventName, eventData, debugToConsole) { };
window.pushPageViewEvent = function (eventName, urlVariableName, url, eventData, debugToConsole) { };
```

**⚠️Breaking change in 5.0.0.** `initialize` previously received positional arguments (`initialize(url, gtmId, attributes, debugToConsole, queryParameters)`). It now receives one options object. Hand-written implementations written for 4.x must be updated; there is no compile-time error, the call simply arrives with different arguments. `updateConsent` is new in 5.0.0 as well, so `UpdateConsentAsync` fails until your script defines it.

The [bundled implementation](https://github.com/ScarletKuro/Blazor.GoogleTagManager/blob/main/src/Blazor.GoogleTagManager/assets/GoogleTagManager.ts) is a good starting point for your own.

