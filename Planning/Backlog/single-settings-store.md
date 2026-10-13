# One place that reads and writes the apps' settings

- **Status:** Done (2026-10-13)
- **Origin:** user, 2026-10-13 ("Is there a single service writing and access the preferences (for settings)?")
- **Related:** [mod-card-size-setting.md](mod-card-size-setting.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [mobile-app-ui.md](../mobile-app-ui.md), [architecture-overview.md](../architecture-overview.md)

## What

There was no single place for the settings the apps remember. Three services each read and wrote MAUI's
`Preferences.Default` themselves, each with its own private key:

| Service | Project | Key | What it stores |
|---|---|---|---|
| `ThemeService` | `Shared/AzurLaneModManager.Ui` | `AppTheme` | the theme choice |
| `ModCardSizeService` | `MobileApp/AzurLaneModManager.MobileApp` | `ModCardSize` | the size of the mod cards |
| `ApiDiscoveryService` | `MobileApp/AzurLaneModManager.MobileApp.ApiIntegration` | `ApiAddress` | the server address the user typed in |

So nothing listed the settings or their keys, a new setting copied the pattern again, and none of it could be tested
without the device's preferences.

## Decided (user, 2026-10-13)

A store by setting key, not a typed member per setting. With typed members, `ThemeChoice` and `ModCardSize` would have
to live in the shared project, so the desktop app would carry the mobile app's card size.

## Done (2026-10-13)

- **A project of its own, `Shared/AzurLaneModManager.Settings`** (plain `net10.0`, no MAUI), so `ApiIntegration`, `Ui`
  and both apps can use it:
  - `Setting`: one member per setting (`Theme`, `ModCardSize`, `ApiAddress`), the one list of what the apps remember.
  - `ISettingsStore`: `Read` and `Write` a text value per setting.
  - `SettingsStoreExtensions`: `ReadChoice` and `WriteChoice` for a setting that is an enum's member, saved by name.
    Nothing saved, or something that is no member, gives the fallback.
- **`PreferencesSettingsStore`** in `Shared/AzurLaneModManager.Ui`: the only class that touches `Preferences`. It maps
  each setting to its stored key; the keys are the same as before, so what was saved is kept.
- **The three services get the store in their constructor** and no longer know a key or `Preferences`. Each still
  decides its own type and fallback (the theme follows the device, the cards are medium).
- **`ApiIntegration` no longer references MAUI Essentials**: the preferences were its only use of it.
- **Both apps register the store** (`MauiProgram` of the mobile app and of the desktop app, which uses `ThemeService`).
- **Tests:** `Tests/Shared/AzurLaneModManager.Settings.Tests` (7 tests) with a store in memory: a choice reads back, is
  saved by its name, the fallback for nothing saved and for a value that is no member, and settings do not mix.

Checked on MuMu: the values saved by the old code were still there after the update; choosing the dark theme and large
cards wrote `AppTheme` and `ModCardSize`, and both were back after a restart of the app.

## Not done

- The three services have no tests of their own: they are in MAUI and Android projects, which the test projects
  cannot reference. The store in memory is in the Settings test project for now; it moves to
  `AzurLaneModManager.Tests.Support` when a second test project needs it.
- The desktop app was built, not run.

The stored values are on the device only (Android: the app's private preferences file); they are not in the mod
catalog and not synced with the Api. That stays.
