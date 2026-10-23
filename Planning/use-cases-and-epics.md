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
| Core mod workflow (import -> catalog -> sync -> apply) | In progress | The use case above. Shared models are built in Mods; the Api serves a real catalog, imports mod directories through pluggable formats, and takes staged uploads (drafts) for the desktop app to use later; the phone syncs the catalog and its files, and can now install/uninstall a mod through its own UI (built 2026-09-26/27, entirely phone-local - see [domain-model.md](domain-model.md)'s "Install state"); uploads from a real desktop UI are not built (the desktop app runs on Windows since 2026-10-06 but has no screens yet). See [domain-model.md](domain-model.md), [mobile-api-contract.md](mobile-api-contract.md), [api.md](api.md). |
| Ship/skin reference catalog | In progress | The game's ships and their skins as reference data, so the app knows them instead of inferring them from a mod's own declared path. The first draft in the mod catalog (`Character`/`CharacterSkin`/`SkinFile`) was never filled and was removed on 2026-10-23; the ships get a database of their own. See [domain-model.md](domain-model.md), "Ships", and [Backlog/ships-reference-data.md](Backlog/ships-reference-data.md). |
| MobileApp discovery of the Api | Planned | mDNS/DNS-SD, manual-IP fallback. See [architecture-overview.md](architecture-overview.md). |
| DesktopApp target platform + real UI | In progress | Platform decided and built (2026-10-06): MAUI on Windows only, sharing the theme and services with the MobileApp through `AzurLaneModManager.Ui`. The real UI (first the import review screen) is not built. See [desktop-app.md](desktop-app.md). |
| MobileApp real UI (replacing debug buttons) | Designing | Full redesign; screen/flow planning in progress, no implementation yet (started 2026-09-25). Whether the debug buttons/Prototyping project survive is still to be decided as part of it. See [mobile-app-ui.md](mobile-app-ui.md). |
| Change tracking + conflict resolution | Designing | `LastChangedAt` and last-known file hashes track changes on both sides; conflicts are shown to the user, who chooses (keep phone / keep Api / keep both as a renamed duplicate). Details still open. See [domain-model.md](domain-model.md), [mobile-app-ui.md](mobile-app-ui.md). |

## Backlog

Everything that is not an epic above (small work items, ideas, deferred items, open bugs and reminders) is not listed here:
each one has its own file in [Backlog/](Backlog/README.md), with an index of what is open and what is done. Examples: the
central progress service, the UI redesign, the update check, the tests in the repository, and the Raspberry Pi test.

Related: [architecture-overview.md](architecture-overview.md), [domain-model.md](domain-model.md),
[mobile-api-contract.md](mobile-api-contract.md).
