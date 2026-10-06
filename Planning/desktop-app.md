# DesktopApp

## Role

Frontend for the mod catalog. Used to import, change and manage mods. Talks to the `Api`, which will
normally be running on the same machine. See [architecture-overview.md](architecture-overview.md).

## Current state

**Decided 2026-10-06 (user): MAUI, Windows only.** `AzurLaneModManager.DesktopApp` targets
`net10.0-windows10.0.19041.0` (MAUI on Windows needs the Windows SDK version in its target; that version is also the
lowest Windows it runs on, Windows 10 2004) and is unpackaged (`WindowsPackageType` `None`), so it runs straight from
its build output. It shares the theme, navigation and dialogs with the MobileApp through `AzurLaneModManager.Ui`, and
the MVVM building blocks through `AzurLaneModManager.Mvvm`. It has a placeholder main page only; the first real screen
is the import review (see [importer.md](importer.md)).

Not shared (yet): the mod cards. The phone's card shows the install state, which the desktop does not have, so the two
cards will differ (user, 2026-10-06). Once the desktop has a library view, see whether a common part (the preview and
the name) is worth sharing; the status part stays per app.

## Open questions

- How it talks to the Api: direct HTTP client assumed (see [architecture-overview.md](architecture-overview.md)'s
  sync model open questions) - not yet designed.
- Whether it needs to handle the Api being on a different device at all (the "usually same device" framing
  implies this is a secondary case, not the primary design target).
