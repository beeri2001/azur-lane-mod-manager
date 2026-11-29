# MobileApp

## Role

Runs on the Android device that has Azur Lane installed. The only one of the three apps that actually
changes the game's files. Discovers and syncs with the `Api` over the local network. See
[architecture-overview.md](architecture-overview.md).

## Current state

The Shizuku-based file access layer is complete and verified on real devices (MuMu emulator, Android 12;
a Samsung phone, Android 16): reading, writing, deleting and creating directories under the Azur Lane
EN/Global install, with a write-in-progress guard for concurrent same-path writes and idempotent
delete/mkdir. Full detail in the project's own memory (`shizuku-file-access-plan`) and
`Docs/shizuku-file-commands.md`. The UI is a home page with status cards (`MainPage`, with `MainViewModel`), a floating
progress window over every page, the mod library, the mod details page, the settings and the Shizuku form
(`ShizukuPage`), all as XAML pages bound to view models (see [mobile-app-ui.md](mobile-app-ui.md) and the
"App structure" section in [architecture-overview.md](architecture-overview.md)). The old debug page with its test
buttons and debug services (the `AzurLaneModManager.MobileApp.Prototyping` project) was removed on 2026-10-13: the
automated tests and the device test scripts cover what it tested. The Updates row in the settings downloads a newer
APK from the mod server and installs it through Android's installer, where the user confirms (`MobileUpdateViewModel`,
`MobileUpdateService`, 2026-11-18; the app has the `REQUEST_INSTALL_PACKAGES` permission for it): see
[Backlog/self-update.md](Backlog/self-update.md).

## Responsibilities (target)

- Discover the Api automatically via mDNS/DNS-SD (Android `NsdManager`), falling back to manual IP entry if
  discovery fails (blocked multicast, etc.) - see [architecture-overview.md](architecture-overview.md).
- Cache the catalog and its own last-known install state locally in SQLite, so the app works (read-only)
  even when the Api is unreachable, and has something to diff against once it reconnects. Decided
  2026-09-23 (user) - see [mobile-api-contract.md](mobile-api-contract.md).
- Apply/remove mods against the real Azur Lane installation using the existing Shizuku file-access layer,
  and report resulting state back to the Api once reachable - full request/response shape in
  [mobile-api-contract.md](mobile-api-contract.md).

## Open questions

- Whether NsdManager discovery needs any extra Android permission handling beyond what Shizuku access
  already requires (to verify once discovery is actually implemented).
- Exact schema for the local SQLite cache - see [mobile-api-contract.md](mobile-api-contract.md)'s open
  questions.
- How this connects to the planned full UI redesign (out of scope here; not to be conflated with it).
