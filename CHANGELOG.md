# Changelog
All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](http://keepachangelog.com/en/1.0.0/)
and this project adheres to [Semantic Versioning](http://semver.org/spec/v2.0.0.html).

## [Unreleased]
### Added
- `DataLayerName` property to `GoogleTagManagerOptions`, which renames the data-layer object. Every write targets the renamed array, and the container script URL gains an `l` query parameter. Names that are not valid JavaScript identifiers are rejected with an `ArgumentException`.
- `InitialDataLayer` property to `GoogleTagManagerOptions`, pushed to the data-layer before the GTM container script is loaded. This covers container settings that GTM only reads at start-up, such as `gtm.blocklist` and `gtm.allowlist`.
- `ConsentDefaults` property to `GoogleTagManagerOptions`, emitted as `gtag('consent', 'default', ...)` before the GTM container script is loaded.
- `UpdateConsentAsync` to `IGoogleTagManager` and `IGoogleTagManagerInterop`, emitted as `gtag('consent', 'update', ...)` for consent changes made after the container is running. `PushAsync` cannot be used for this, because the consent API only reads the array-like `arguments` entry that `gtag()` pushes. Adding the members is a breaking change for anyone implementing these interfaces themselves.
- `updateConsent` function to the JavaScript module. Setups using `ImportJsAutomatically = false` have to provide their own global `updateConsent(consentSettings, debugToConsole)` before calling `UpdateConsentAsync`.
- `initialDataLayer`, `consentDefaults` and `dataLayerName` values on the JavaScript `initialize` options object.

### Changed
- **BREAKING**: the JavaScript `initialize` function now takes a single options object. The positional form `initialize(url, gtmId, attributes, debugToConsole, queryParameters)` has been removed. This only affects users of `ImportJsAutomatically = false` who hand-write a global `initialize` — there is no compile-time error, the call simply arrives with different arguments. See the README for the new contract.
- The data-layer can now contain array-like `arguments` entries, pushed by the consent calls. They have no `event` property, so consumer code that reads `item.event` for every data-layer entry without a null check, for example `dataLayer.filter(item => item.event.startsWith('gtm'))`, has to be adjusted. This shape mirrors Google's own `gtag()` shim and is the only one the consent API accepts.


## [4.0.0] - 2026-08-11
### Added
- `QueryParameters` property to `GoogleTagManagerOptions` for GTM script URL parameters such as `gtm_auth` and `gtm_preview`.
- `net9.0` and `net10.0` target frameworks.
- `Url` property to `GoogleTagManagerOptions`.
- `url` parameter in `IGoogleTagManagerInterop.InitializeAsync`.

## [3.0.0] - 2024-08-26
### Removed
- `IGoogleTagManagerInterop` from `IGoogleTagManager`.

### Added
- `IGoogleTagManagerInterop`
- `ImportJsAutomatically` to `GoogleTagManagerOptions`.

## [2.0.0] - 2024-05-27
#### Removed
- Drop NET5 support.

## [1.1.1] - 2022-06-19
#### Added
- Nuget Source Link support.

## [1.1.0] - 2022-05-18
#### Added
- New IsInitialized property in IGoogleTagManager

## [1.0.2] - 2022-05-18
#### Added
- New DebugToConsole property in GoogleTagManagerOptions.

### Changed
- Code formatting.

## [1.0.1] - 2022-05-17
### Fixed
- Tracking would not be enabled by default.

## [1.0.0] - 2022-05-17
#### Added
- Trim support.

### Changed
- Remove Havit.Core.

[Unreleased]: https://github.com/ScarletKuro/Blazor.GoogleTagManager/compare/HEAD..4.0.0
[4.0.0]: https://github.com/ScarletKuro/Blazor.GoogleTagManager/compare/3.0.0..4.0.0
[3.0.0]: https://github.com/ScarletKuro/Blazor.GoogleTagManager/compare/2.0.0..3.0.0
[2.0.0]: https://github.com/ScarletKuro/Blazor.GoogleTagManager/compare/1.1.1..2.0.0
[1.1.1]: https://github.com/ScarletKuro/Blazor.GoogleTagManager/compare/1.1.0..1.1.1
[1.1.0]: https://github.com/ScarletKuro/Blazor.GoogleTagManager/compare/1.0.2..1.1.0
[1.0.2]: https://github.com/ScarletKuro/Blazor.GoogleTagManager/compare/1.0.1..1.0.2
[1.0.1]: https://github.com/ScarletKuro/Blazor.GoogleTagManager/compare/1.0.0..1.0.1
[1.0.0]: https://github.com/ScarletKuro/Blazor.GoogleTagManager/commits/1.0.0
