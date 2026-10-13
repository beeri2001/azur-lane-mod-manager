# One place that reads and writes the apps' settings

- **Status:** To do (no decision on the shape yet)
- **Origin:** user, 2026-10-13 ("Is there a single service writing and access the preferences (for settings)?")
- **Related:** [mod-card-size-setting.md](mod-card-size-setting.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

There is no single place for the settings the apps remember. Three services each read and write MAUI's
`Preferences.Default` themselves, each with its own private key:

| Service | Project | Key | What it stores |
|---|---|---|---|
| `ThemeService` | `Shared/AzurLaneModManager.Ui` | `AppTheme` | the theme choice |
| `ModCardSizeService` | `MobileApp/AzurLaneModManager.MobileApp` | `ModCardSize` | the size of the mod cards |
| `ApiDiscoveryService` | `MobileApp/AzurLaneModManager.MobileApp.ApiIntegration` | `ApiAddress` | the server address the user typed in |

So nothing lists the settings or their keys, a new setting copies the pattern again, and none of these services can be
tested without the device's preferences.

## Idea

One settings store that owns the keys and does the reading and writing; the services ask it and no longer touch
`Preferences`. Things to work out:

- **Where it lives.** The shared `Ui` project fits the theme and the card size. `ApiDiscoveryService` is in its own
  project, which would have to reference the store's project or get the store through an interface.
- **Its shape.** Typed members per setting (a theme, a card size, an address), or a small typed get and set by key with
  the keys in one list.
- **Tests.** An interface makes a store in memory possible, so the services' remembering can be tested.
- **The desktop app** uses `ThemeService` too, so the store has to work on Windows as well.

The stored values are on the device only (Android: the app's private preferences file); they are not in the mod
catalog and not synced with the Api. That stays.
