# Architecture overview

## Roles

- **Api** - the central mod-catalog service. Owns all data (the database); the single source of truth
  both other apps read from and write to. Runs on Windows.
- **DesktopApp** - a frontend for the catalog. Used to import, change and manage mods. Will normally run
  on the *same device* as the Api (see "Topology" below).
- **MobileApp** - runs on the Android device that has Azur Lane installed. Discovers the Api on the local
  network, syncs the catalog, and is the only one of the three that actually touches the game's files (via
  the Shizuku-based file access layer, already built - see [mobile-app.md](mobile-app.md)).

```
+------------------+        same device, most of the time
|   DesktopApp     |<------------------------------+
|   (frontend)     |                                |
+------------------+                                v
                                              +--------------+
                                              |     Api      |  <- owns the database /
                                              | (Windows)    |     mod catalog
                                              +--------------+
                                                     ^
                                                     | LAN, mDNS discovery
                                                     v
                                              +--------------+
                                              |  MobileApp   |  <- applies mods to the
                                              |  (Android)   |     Azur Lane install via
                                              +--------------+     Shizuku
```

## Topology

- Api + DesktopApp: expected to usually be co-located on the same Windows machine. Decided 2026-10-16 (user): the Api
  is independent of the DesktopApp and keeps running when it closes. The two are shipped together; the DesktopApp
  manages (starts) the Api as long as it stays where it was packed, and uses any running Api it finds. A moved or
  separately released Api is the user's to run. On Windows a small tray program runs the Api in its own process (and
  starts with Windows); the Api itself stays headless and cross-platform. Details in [desktop-app.md](desktop-app.md).
- MobileApp: a separate device on the same local network. Not always reachable (phone leaves the network,
  Api isn't running, etc.) - the MobileApp side needs to tolerate the Api being absent.

## Discovery

The MobileApp finds the Api automatically via **mDNS/DNS-SD**: the Api advertises a service (e.g.
`_azurlanemodmanager._tcp.local`) as soon as it starts, and the MobileApp browses for that service type in
the background. No IP entry or QR scanning needed in the normal case.

Built 2026-09-25, with an automatic fallback: the app asks the network's gateway at the Api's default port at once (on
an emulator that is the host computer), and when mDNS has found nothing within a few seconds (a router that blocks
multicast) it also asks the other addresses of its own subnet; a typed address remains as a last resort. Details in
[api.md](api.md).

What discovery reports is platform-neutral, in `AzurLaneModManager.ApiSearch` (since 2026-11-05; before in
`ApiContract`): `IApiDiscovery` (its state and the Api it found), `DiscoveredApi`, `ApiDiscoveryState` and the
`ApiDiscoveryStateChanged` event. Only what the Api advertises (the service type and the default port, `ApiDiscovery`)
stays in `ApiContract.Discovery`, which the Api references too. What both apps search with is in the same project
(since 2026-10-16): `ApiAddressParser` (a typed address), `ApiIdentityChecker` (whether an address answers like the Api),
`SavedApiAddress` and `ApiSearchState` (the state of a search, published in order). The Android search (`MobileApiDiscovery` in `MobileApp.ApiIntegration`) and
the desktop's (`DesktopApiDiscovery` in `DesktopApp.ApiIntegration`, which also starts the Api shipped with the desktop
app; see [desktop-app.md](desktop-app.md)) implement `IApiDiscovery`, and the sync only knows the interface.

Caveat: mDNS relies on multicast (UDP 224.0.0.251:5353), which a minority of routers or "AP isolation"
guest networks block. A manual-IP fallback should exist for that case, but it's a fallback, not the primary
flow.

Decided 2026-09-23 (user).

## Trust model

**No auth for now - LAN presence is treated as sufficient trust.** Any device that can reach the Api's port
on the local network can use it. Accepted as fine for the target use case (single-user home network).
Revisit if the Api is ever exposed beyond the LAN, or if multi-user/shared-network use becomes a real
scenario.

Decided 2026-09-23 (user).

## Sync model

Designed - see [domain-model.md](domain-model.md) (the shared entities and the desired-vs-actual install
state pattern) and [mobile-api-contract.md](mobile-api-contract.md) (the endpoints and the typical flow).
Summary:
- The Api is the source of truth (SQLite), both for catalog metadata and for the mod files themselves.
- The DesktopApp talks to the Api directly over HTTP - no offline handling needed, since it's expected to
  be co-located with the Api almost all the time.
- The MobileApp is the one that needs real offline handling: it keeps its own local SQLite cache of the
  catalog and its last-known install state, diffs against the Api when it reconnects, and always initiates
  the conversation (the Api never calls out to it).

Remaining open questions live in [mobile-api-contract.md](mobile-api-contract.md) and
[domain-model.md](domain-model.md) (partial-failure handling, conflict rules, local cache schema, etc.).

## App structure (the apps with a UI)

Written 2026-09-25 with the MVVM rework of the mobile app; the desktop app is meant to follow the same structure.

- **MVVM, no code-behind logic.** A page is XAML that binds to a view model (`Command="{Binding ...}"`); its code-behind
  only sets the binding context (and, where the page has view-specific work such as the number of columns, does that).
  UI actions are commands on the view model. **Never `async void` and never `_ = SomeAsync();`**: background work uses
  `Task.Run` without an await, commands run asynchronous work and report failures.
- **`AzurLaneModManager.Mvvm`** (its own project: the Api has no use for it): `ViewModelBase` (property change
  notification and the helpers that create commands), `RelayCommand` and `AsyncRelayCommand` (an async command cannot
  be started again while it runs; a failure is reported and never escapes) and `IErrorReporter` (where failures that
  nobody can catch end up; the mobile app logs them and stops an attached debugger).
- **Events between parts of the app: `IEventBus`** (`AzurLaneModManager/Shared/AzurLaneModManager.Events`). Typed events derive from
  `AppEvent` (`ApiDiscoveryStateChanged`, `SyncStateChanged`); `Publish` calls every subscriber of that event type,
  `Subscribe` returns an `IDisposable` to unsubscribe, a subscriber can ask for delivery on the main thread
  (`EventDelivery.OnMainThread`), and a handler may return a Task (the bus reports a failing task). A handler that
  throws does not stop the others. `PublishAsync` (since 2026-11-06) does the same and completes once every handler
  has finished, for a publisher that must know the work is done. Parts of the app do not hold references to each other just to listen.
- **Navigation and dialogs go through services**: `INavigationService` (push a page, push or close a modal, by view
  model) and `IDialogService` (prompt, alert); a view model never touches a page. `PageRegistry` maps a view model to its
  page, filled by `AddPage<TPage, TViewModel>()` in the mobile app's `MauiProgram`.
- **`AzurLaneModManager.Ui`** (since 2026-10-06): the MAUI code both apps share, built for Android and Windows: the
  theme (`AppColors`, `Styles.xaml`, `ThemeService`), the navigation and dialog services above, `MainThreadGuard`, and
  the views both apps' pages place (the status card, a setting's choices, the theme's choices, the credits).
  App-specific UI (the mod cards with their install state, the colour of each Shizuku state) stays in each app.
- **Settings go through one store: `ISettingsStore`** (`AzurLaneModManager/Shared/AzurLaneModManager.Settings`, since
  2026-10-13). `Setting` lists everything the apps remember on the device (the theme, the mod card size, the typed
  server address, the desktop app's last export directory); the store reads and writes a text value per setting, and
  `ReadChoice` / `WriteChoice` do that for an enum, with a fallback when nothing valid is saved. The service that owns a setting decides its type and its
  fallback (`ThemeService`, `ModCardSizeService`, `MobileApiDiscovery`). `PreferencesSettingsStore` in
  `AzurLaneModManager.Ui` is the only class that touches MAUI's `Preferences`, and holds the stored key of each
  setting. Settings stay on the device: they are not in the mod catalog and not synced with the Api.

## Known limitation: sync only happens when Api and MobileApp are online together

Since the Api normally runs on the same PC as `DesktopApp` (see "Topology") and there's no cloud or
always-on component, a catalog change made on `DesktopApp` doesn't reach `MobileApp` until both the Api's
host PC is on *and* the phone is on the same LAN with the app able to sync, at the same time. Nothing is
lost - the change sits in the Api's SQLite database (which persists across restarts) until that next
overlap - but it can feel like "the phone never got the update" if, say, the PC is shut down again before
the phone ever connects.

Noted 2026-09-23 (user), explicitly **not being solved now**. Candidate future mitigations, not designed:
- Keep the Api running as a background service independent of whether `DesktopApp`'s UI is open (helps
  "desktop app closed" but not "PC shut down entirely" - ties into the Api process-model open question).
- A visible "N changes haven't reached your phone yet" indicator in `DesktopApp` while the PC is still on,
  so the user knows to open `MobileApp` before shutting down - cheap, addresses the habit/timing problem
  without solving the underlying "Api isn't always reachable" constraint.
- Hosting the Api somewhere always-on (contradicts the current "same device as the frontend, most of the
  time" assumption - a real architecture change, not a tweak).

## Data ownership recap

| Concern                              | Owner        |
|---------------------------------------|--------------|
| Mod catalog / database                | Api          |
| Import / edit / manage mods           | DesktopApp   |
| Writing to the Azur Lane installation | MobileApp    |

## Open items to resolve before implementation starts

1. ~~Api process model when co-located with DesktopApp~~ - decided 2026-10-16: a Windows tray program runs it in its
   own process (see "Topology").
2. ~~`DesktopApp`'s actual target platform~~ - decided 2026-10-06: MAUI on Windows only, see
   [desktop-app.md](desktop-app.md).
3. Remaining open questions in [domain-model.md](domain-model.md) and
   [mobile-api-contract.md](mobile-api-contract.md) (partial-failure handling, conflict rules, mod file
   storage layout on disk, local cache schema).
