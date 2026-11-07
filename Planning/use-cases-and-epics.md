# Use cases & epics

The general use-case the whole suite is being built around, and a running list of the larger
features/initiatives ("epics") needed to get there. Individual technical decisions live in the other
Planning docs; this one tracks *what* we're building and *why*, so it doesn't get lost across sessions.

## Core use case: import a mod and apply it in-game

This is the scenario every other design decision in this directory is validated against (see
[domain-model.md](domain-model.md)'s worked examples).

1. User has a mod file (or set of files) on their PC - e.g. downloaded from Discord - such as
   Amagi(CV)'s "Throne of Fallen Petals" live2d skin, or a loading-screen background rework.
2. User imports it through `DesktopApp`: picks the file(s), fills in metadata (name, character/ship if
   applicable, category, which in-game file each part replaces).
3. `DesktopApp` uploads the mod (metadata + file bytes) to the `Api`. The Api stores metadata in its SQLite
   catalog and the file bytes in its own data directory (see [api.md](api.md)).
4. `MobileApp`, once on the same local network as the Api (discovered via mDNS), syncs the catalog and downloads the
   mod's files to the phone.
5. User marks the mod "installed" **on the phone** (decided 2026-09-26: install state is entirely the phone's own; the
   Api and `DesktopApp` have no say over which mods are installed, and are never told).
6. `MobileApp` writes that mod's files over the real Azur Lane bundles via the Shizuku file-access layer, from its own
   local copy - immediately, with nothing to report back to anything.
7. User opens Azur Lane and sees the mod applied. Uninstalling is the same flow in reverse, on the phone: `MobileApp`
   deletes the target files (idempotent) and lets the game re-download its own genuine copy.

Full technical shape of this flow: [mobile-api-contract.md](mobile-api-contract.md)'s "Sync flow" section.

## Epics

Status: **Done** (built and verified) / **Planned** (designed, not built) / **Designing** (this Planning
directory, in progress) / **Idea** (noted, not scoped) / **Deferred** (explicitly parked).

| Epic | Status | Notes |
|---|---|---|
| Mobile file access foundation (Shizuku) | Done | Read/write/delete/mkdir on the Azur Lane install, verified on MuMu + a real phone, with concurrency safety. See `shizuku-file-access-plan` memory, `Docs/shizuku-file-commands.md`. |
| Core mod workflow (import -> catalog -> sync -> apply) | Done | The use case above. The desktop app imports a directory or files through the importer, reviews the proposed mods and uploads them to the Api as drafts (2026-10-18), and edits, duplicates, deletes and exports them (2026-10-20); the phone syncs the catalog and its files and installs or uninstalls a mod through its own UI (2026-09-26/27, entirely phone-local - see [domain-model.md](domain-model.md)'s "Install state"). Open is a fresh import of real downloaded mods ([Backlog/importer-real-world-problems.md](Backlog/importer-real-world-problems.md)). See [desktop-app.md](desktop-app.md), [importer.md](importer.md), [mobile-api-contract.md](mobile-api-contract.md), [api.md](api.md). |
| Ship/skin reference catalog | Done | The game's ships and their skins as reference data of our own (2026-10-28), which the Api fetches into its own ship catalog and serves; mods refer to their ships by id. A new ship reaches the list only when the data is published again ([Backlog/ship-list-lags-behind-the-game.md](Backlog/ship-list-lags-behind-the-game.md)). See [domain-model.md](domain-model.md), "Ships", and [Backlog/ships-reference-data.md](Backlog/ships-reference-data.md). |
| Discovery of the Api | Done | mDNS/DNS-SD, a scan of the local network as a fallback, and an address entered by hand, in both apps. See [architecture-overview.md](architecture-overview.md) and [Backlog/discovery-port-limit.md](Backlog/discovery-port-limit.md). |
| DesktopApp target platform + real UI | Done | MAUI on Windows only (2026-10-06), sharing the theme and services with the MobileApp through `AzurLaneModManager.Ui`; every screen of its build order is built (the last, maintenance, 2026-10-28). See [desktop-app.md](desktop-app.md). |
| MobileApp real UI (replacing debug buttons) | Done | The UI redesign (2026-10-13): a home page with status cards, the library, the mod details page, the settings and the floating progress window; the debug page and the Prototyping project are deleted. Open is the review of its texts ([Backlog/review-all-texts.md](Backlog/review-all-texts.md)). See [mobile-app-ui.md](mobile-app-ui.md). |
| Change tracking + conflict resolution | Designing | `LastChangedAt` and last-known file hashes track changes on both sides; conflicts are shown to the user, who chooses (keep phone / keep Api / keep both as a renamed duplicate). Not built: mods are only edited through the Api (the desktop app), so the phone has no changes of its own to send yet. Details still open. See [domain-model.md](domain-model.md), [mobile-app-ui.md](mobile-app-ui.md). |

## Backlog

Everything that is not an epic above (small work items, ideas, deferred items, open bugs and reminders) is not listed here:
each one has its own file in [Backlog/](Backlog/README.md), with an index of what is open and what is done. Examples: the
central progress service, the UI redesign, the update check, the tests in the repository, and the Raspberry Pi test.

Related: [architecture-overview.md](architecture-overview.md), [domain-model.md](domain-model.md),
[mobile-api-contract.md](mobile-api-contract.md).
