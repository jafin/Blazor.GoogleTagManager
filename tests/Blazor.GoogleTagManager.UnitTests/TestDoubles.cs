using Blazor.GoogleTagManager.Interop;
using Microsoft.AspNetCore.Components;

namespace Blazor.GoogleTagManager.UnitTests;

/// <summary>
/// Records what <see cref="IGoogleTagManager"/> hands to the interop layer, so tests can assert
/// both that a guard rejected a value and that a valid value made it all the way through.
/// </summary>
internal sealed class RecordingInterop : IGoogleTagManagerInterop
{
    public GoogleTagManagerInitializationOptions? InitializationOptions { get; private set; }

    public int InitializeCallCount { get; private set; }

    public Task InitializeAsync(GoogleTagManagerInitializationOptions options)
    {
        InitializationOptions = options;
        InitializeCallCount++;

        return Task.CompletedTask;
    }

    public Task UpdateConsentAsync(Dictionary<string, object?> consentSettings, bool debugToConsole) => Task.CompletedTask;

    public Task PushAsync(object data, bool debugToConsole) => Task.CompletedTask;

    public Task PushEventAsync(string eventName, object? eventData, bool debugToConsole) => Task.CompletedTask;

    public Task PushPageViewAsync(string pageViewEventName, string pageViewUrlVariableName, string url, object? additionalData, bool debugToConsole) => Task.CompletedTask;
}

/// <summary>
/// The concrete <see cref="NavigationManager"/> is abstract and only needed to satisfy the
/// constructor; no test in this project navigates.
/// </summary>
internal sealed class TestNavigationManager : NavigationManager
{
    public TestNavigationManager() => Initialize("https://localhost/", "https://localhost/");
}
