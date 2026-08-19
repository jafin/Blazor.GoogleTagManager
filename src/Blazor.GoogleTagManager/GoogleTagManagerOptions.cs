using System.Collections.Generic;

namespace Blazor.GoogleTagManager;

/// <summary>
/// Options for <see cref="GoogleTagManager"/>.
/// </summary>
public class GoogleTagManagerOptions
{
    /// <summary>
    /// Gets or sets the URL of the Google Tag Manager script.
    /// For more information, see <see href="https://developers.google.com/tag-platform/tag-manager/server-side/custom-domain">Custom Domain for Google Tag Manager</see>.
    /// <para/>
    /// The default value is <c>https://www.googletagmanager.com</c>.
    /// </summary>
    /// <remarks>
    /// Do not add a trailing slash '/' at the end of the URL.
    /// </remarks>
    public string Url { get; set; } = "https://www.googletagmanager.com";

    /// <summary>
    /// Gets or sets the GTM-ID.
    /// The default value is an empty string.
    /// </summary>
    public string GtmId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Google Tag Manager script attributes.
    /// The default value is an empty dictionary.
    /// </summary>
    public Dictionary<string, string> Attributes { get; set; } = new();

    /// <summary>
    /// Gets or sets additional query parameters for the Google Tag Manager script URL.
    /// This can be used for values such as <c>gtm_auth</c> and <c>gtm_preview</c>.
    /// The default value is an empty dictionary.
    /// </summary>
    public Dictionary<string, string> QueryParameters { get; set; } = new();

    /// <summary>
    /// Gets or sets the name of the global data-layer array.
    /// For more information, see <see href="https://developers.google.com/tag-platform/tag-manager/web/datalayer#rename_the_data_layer">Rename the data layer</see>.
    /// <para>
    /// When this differs from <c>dataLayer</c>, the container script URL gains an <c>l</c> query parameter
    /// and every push targets <c>window[name]</c>. The Google Tag Manager container must be configured for the same name.
    /// </para>
    /// The default value is <c>"dataLayer"</c>.
    /// </summary>
    /// <remarks>
    /// The name must be a valid JavaScript identifier, otherwise <see cref="IGoogleTagManager.InitializeAsync"/> throws.
    /// Third-party snippets and browser tooling that read <c>window.dataLayer</c> directly will not see a renamed data-layer.
    /// </remarks>
    public string DataLayerName { get; set; } = "dataLayer";

    /// <summary>
    /// Gets or sets values pushed to the data-layer before the Google Tag Manager container script is loaded.
    /// Use this for container configuration that GTM only reads while the container starts up, such as
    /// <see href="https://developers.google.com/tag-platform/tag-manager/web/restrict">gtm.blocklist / gtm.allowlist</see>.
    /// The default value is an empty dictionary.
    /// </summary>
    /// <remarks>
    /// Values are serialized by their runtime type through reflection. Use primitives, strings, arrays and
    /// dictionaries only - a custom type placed here can be serialized as <c>{}</c> in a trimmed application,
    /// because the trim analyzer cannot see the members being serialized.
    /// <para>
    /// With <see cref="ImportJsAutomatically"/> set to <c>false</c>, this is only honoured when your own global
    /// <c>initialize</c> function reads the matching key off its options object. See <see cref="ImportJsAutomatically"/>.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// options.InitialDataLayer["gtm.blocklist"] = new[] { "lcl", "cl" };
    /// </code>
    /// </example>
    public Dictionary<string, object?> InitialDataLayer { get; set; } = new();

    /// <summary>
    /// Gets or sets the default <see href="https://developers.google.com/tag-platform/security/guides/consent">consent state</see>.
    /// It is emitted as <c>gtag('consent', 'default', ...)</c> before the Google Tag Manager container script is loaded.
    /// The default value is an empty dictionary, which leaves the consent state untouched.
    /// <para/>
    /// Use <see cref="IGoogleTagManager.UpdateConsentAsync"/> to change the state after the visitor makes a choice.
    /// </summary>
    /// <remarks>
    /// Values are serialized by their runtime type through reflection. Use primitives, strings, arrays and
    /// dictionaries only - a custom type placed here can be serialized as <c>{}</c> in a trimmed application,
    /// because the trim analyzer cannot see the members being serialized.
    /// <para>
    /// With <see cref="ImportJsAutomatically"/> set to <c>false</c>, this is only honoured when your own global
    /// <c>initialize</c> function reads the matching key off its options object. See <see cref="ImportJsAutomatically"/>.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// options.ConsentDefaults["ad_storage"] = "denied";
    /// options.ConsentDefaults["analytics_storage"] = "denied";
    /// </code>
    /// </example>
    public Dictionary<string, object?> ConsentDefaults { get; set; } = new();

    /// <summary>
    /// Gets or sets the name of the event pushed when a page-view is tracked.
    /// The default value is <c>"virtualPageView"</c>.
    /// </summary>
    public string PageViewEventName { get; set; } = "virtualPageView";

    /// <summary>
    /// Gets or sets the name of the variable to be used for the URL when a page-view is tracked.
    /// The default value is <c>"pageUrl"</c>.
    /// </summary>
    public string PageViewUrlVariableName { get; set; } = "pageUrl";

    /// <summary>
    /// Gets or sets a value indicating whether to print logs in the browser console.
    /// Do not use in production.
    /// The default value is <c>false</c>.
    /// </summary>
    public bool DebugToConsole { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to import the JavaScript <c>'_content/Blazor.GoogleTagManager/GoogleTagManager.js'</c> file automatically.
    /// <para>
    /// If you disable this option, you must manually import your own JavaScript via the <c>script</c> tag.
    /// </para>
    /// The default value is <c>true</c>.
    /// </summary>
    /// <remarks>
    /// When disabled, the library calls the global functions <c>initialize(options)</c>,
    /// <c>updateConsent(consentSettings, debugToConsole)</c>, <c>push(data, debugToConsole)</c>,
    /// <c>pushEvent(eventName, eventData, debugToConsole)</c> and
    /// <c>pushPageViewEvent(pageViewEventName, pageViewUrlVariableName, url, additionalData, debugToConsole)</c>,
    /// so your own script has to define all of them. The <c>initialize</c> options object carries <c>url</c>,
    /// <c>gtmId</c>, <c>attributes</c>, <c>debugToConsole</c>, <c>queryParameters</c>, <c>initialDataLayer</c>,
    /// <c>consentDefaults</c> and <c>dataLayerName</c>.
    /// <para>
    /// A script written for 4.x, when <c>initialize</c> still took positional arguments, keeps running without any
    /// error and simply reads nothing from the object, so every option it does not look up is silently dropped.
    /// </para>
    /// </remarks>
    public bool ImportJsAutomatically { get; set; } = true;
}
