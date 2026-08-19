using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Blazor.GoogleTagManager.Interop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Options;

namespace Blazor.GoogleTagManager;

/// <summary>
/// Implementation for <see cref="IGoogleTagManager"/>.
/// </summary>
public class GoogleTagManager : IGoogleTagManager
{
    private readonly GoogleTagManagerOptions _gtmOptions;
    private readonly NavigationManager _navigationManager;
    private readonly IGoogleTagManagerInterop _googleTagManagerInterop;

    /// <inheritdoc/>
    public bool IsInitialized { get; private set; }

    /// <inheritdoc/>
    public bool IsTackingEnabled { get; private set; } = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="GoogleTagManager"/> class.
    /// </summary>
    /// <param name="gtmOptions">The options for Google Tag Manager.</param>
    /// <param name="navigationManager">The navigation manager.</param>
    /// <param name="googleTagManagerInterop">The interop service for Google Tag Manager.</param>
    public GoogleTagManager(
        IOptions<GoogleTagManagerOptions> gtmOptions,
        NavigationManager navigationManager,
        IGoogleTagManagerInterop googleTagManagerInterop)
    {
        _gtmOptions = gtmOptions.Value;
        _navigationManager = navigationManager;
        _googleTagManagerInterop = googleTagManagerInterop;
    }

    /// <inheritdoc/>
    public void EnableTracking() => IsTackingEnabled = true;

    /// <inheritdoc/>
    public void DisableTracking() => IsTackingEnabled = false;

    /// <inheritdoc/>
    public async Task InitializeAsync()
    {
        if (IsInitialized)
        {
            return;
        }

        if (string.IsNullOrEmpty(_gtmOptions.Url))
        {
            throw new ArgumentException("URL cannot be empty.", nameof(_gtmOptions.Url));
        }

        if (string.IsNullOrEmpty(_gtmOptions.GtmId))
        {
            throw new ArgumentException("GTM Id cannot be empty.", nameof(_gtmOptions.GtmId));
        }

        if (string.IsNullOrEmpty(_gtmOptions.DataLayerName))
        {
            throw new ArgumentException("Data-layer name cannot be empty.", nameof(_gtmOptions.DataLayerName));
        }

        if (!IsValidDataLayerName(_gtmOptions.DataLayerName))
        {
            throw new ArgumentException(
                $"Data-layer name '{_gtmOptions.DataLayerName}' is not a valid JavaScript identifier. It must start with a letter, '_' or '$', and may only contain letters, digits, '_' and '$'.",
                nameof(_gtmOptions.DataLayerName));
        }

        await _googleTagManagerInterop.InitializeAsync(new GoogleTagManagerInitializationOptions
        {
            Url = _gtmOptions.Url,
            GtmId = _gtmOptions.GtmId,
            Attributes = _gtmOptions.Attributes,
            QueryParameters = _gtmOptions.QueryParameters,
            DataLayerName = _gtmOptions.DataLayerName,
            InitialDataLayer = _gtmOptions.InitialDataLayer,
            ConsentDefaults = _gtmOptions.ConsentDefaults,
            DebugToConsole = _gtmOptions.DebugToConsole
        });

        IsInitialized = true;
    }

    /// <inheritdoc/>
    public async Task UpdateConsentAsync(Dictionary<string, object?> consentSettings)
    {
        if (!IsTackingEnabled)
        {
            return;
        }

        await InitializeAsync();
        await _googleTagManagerInterop.UpdateConsentAsync(consentSettings, _gtmOptions.DebugToConsole);
    }

    /// <inheritdoc/>
    public async Task PushAsync(object data)
    {
        if (!IsTackingEnabled)
        {
            return;
        }

        await InitializeAsync();
        await _googleTagManagerInterop.PushAsync(data, _gtmOptions.DebugToConsole);
    }

    /// <inheritdoc/>
    public async Task PushEventAsync(string eventName, object? eventData = null)
    {
        if (!IsTackingEnabled)
        {
            return;
        }

        await InitializeAsync();
        await _googleTagManagerInterop.PushEventAsync(eventName, eventData, _gtmOptions.DebugToConsole);
    }

    /// <inheritdoc/>
    public Task PushPageViewAsync(object? additionalData = null) => PushPageViewCoreAsync(_navigationManager.Uri, additionalData);

    /// <inheritdoc/>
    async Task IGoogleTagManager.PushPageViewAsync(LocationChangedEventArgs? args)
    {
        if (!IsTackingEnabled)
        {
            return;
        }

        if (args is null)
        {
            // App firstRender
            await PushPageViewAsync();
        }
        else
        {
            await PushPageViewCoreAsync(args.Location, new Dictionary<string, string> { { "isNavigationIntercepted", args.IsNavigationIntercepted.ToString() } });
        }
    }

    private async Task PushPageViewCoreAsync(string url, object? additionalData = null)
    {
        if (!IsTackingEnabled)
        {
            return;
        }

        await InitializeAsync();
        await _googleTagManagerInterop.PushPageViewAsync(_gtmOptions.PageViewEventName, _gtmOptions.PageViewUrlVariableName, url, additionalData, _gtmOptions.DebugToConsole);
    }

    // char.IsAsciiLetterOrDigit is .NET 7+ and this library targets net6.0 upward, so the ASCII
    // ranges are spelled out. Regex is avoided deliberately: the project is trimmable and
    // System.Text.RegularExpressions is a heavy dependency for a check this small.
    private static bool IsValidDataLayerName(string name)
    {
        for (var i = 0; i < name.Length; i++)
        {
            var character = name[i];
            var isLetter = (character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z');
            var isDigit = character >= '0' && character <= '9';

            if (isLetter || character == '_' || character == '$')
            {
                continue;
            }

            if (isDigit && i > 0)
            {
                continue;
            }

            return false;
        }

        return true;
    }
}
