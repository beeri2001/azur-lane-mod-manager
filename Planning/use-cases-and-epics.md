# Use cases & epics

The general use-case the whole suite is being built around, and a running list of the larger
features/initiatives ("epics") needed to get there. Individual technical decisions live in the other
Planning docs; this one tracks *what* we're building and *why*, so it doesn't get lost across sessions.

## Core use case: import a mod and apply it in-game

This is the scenario every other design decision in this folder is validated against (see
[domain-model.md](domain-model.md)'s worked examples).

1. User has a mod file (or set of files) on their PC - e.g. downloaded from Discord - such as
   Amagi(CV)'s "Throne of Fallen Petals" live2d skin, or a loading-screen background rework.
2. User imports it through `DesktopApp`: picks the file(s), fills in metadata (name, character/ship if
   applicable, category, which in-game file each part replaces).
3. `DesktopApp` uploads the mod (metadata + file bytes) to the `Api`. The Api stores metadata in its SQLite
   catalog and the file bytes in its own data directory (see [api.md](api.md)).
4. User marks the mod "installed" (from either `DesktopApp` or `MobileApp` - "desired state").
5. `MobileApp`, once on the same local network as the Api (discovered via mDNS), syncs the catalog and
   notices a mod where desired state != what's actually on the phone.
6. `MobileApp` (which has already synced the whole library to the phone) writes that mod's files over the
   real Azur Lane bundles via the Shizuku file-access layer, then reports back what it actually wrote.
7. User opens Azur Lane and sees the mod applied. Uninstalling is the same flow in reverse (desired state
   -> false, `MobileApp` deletes the target files - already idempotent).

Full technical shape of this flow: [mobile-api-contract.md](mobile-api-contract.md)'s "Sync flow" section.

## Epics

Status: **Done** (built and verified) / **Planned** (designed, not built) / **Designing** (this Planning
folder, in progress) / **Idea** (noted, not scoped) / **Deferred** (explicitly parked).

| Epic | Status | Notes |
|---|---|---|
| Mobile file access foundation (Shizuku) | Done | Read/write/delete/mkdir on the Azur Lane install, verified on MuMu + a real phone, with concurrency safety. See `shizuku-file-access-plan` memory, `docs/shizuku-file-commands.md`. |
| Core mod workflow (import -> catalog -> sync -> apply) | In progress | The use case above. Shared models are built in Core and the phone has a local SQLite catalog with a first mod list screen (2026-09-25); the Api now serves a real catalog (118 imported mods, downloads verified byte-identical, 2026-09-25) and imports mod folders through pluggable formats; the phone-side sync, uploads from the desktop app and applying mods from the catalog are not built. See [domain-model.md](domain-model.md), [mobile-api-contract.md](mobile-api-contract.md), [api.md](api.md). |
| Character/skin reference catalog | Designing | `Character`/`CharacterSkin`/`SkinFile` schema drafted so the app knows character-skin -> bundle-file mappings as real data, not just inferred from a mod's own declared path. See [domain-model.md](domain-model.md). Populating it (manual curation vs. scraping game data) is a separate, unscoped effort. |
| MobileApp discovery of the Api | Planned | mDNS/DNS-SD, manual-IP fallback. See [architecture-overview.md](architecture-overview.md). |
| DesktopApp target platform + real UI | Planned, blocked | Currently only builds for Android despite being the desktop frontend - platform decision needed first. See [desktop-app.md](desktop-app.md). |
| MobileApp real UI (replacing debug buttons) | Designing | Full redesign; screen/flow planning in progress, no implementation yet (started 2026-09-25). Whether the debug buttons/Prototyping project survive is still to be decided as part of it. See [mobile-app-ui.md](mobile-app-ui.md). |
| Recognize and consolidate mods of the same skin | Idea | Mods from different packs stay separate at import (user, 2026-09-25), e.g. the Amagi skin's live2d mod and its painting/shipyard-icon mod. Later: recognize that mods belong to the same skin, and consolidate mods when a pack isn't grouped per ship/skin. See [api.md](api.md) (import formats), [domain-model.md](domain-model.md) (`SkinFileId`, character catalog). |
| Mod detection via file ownership | Idea | A bundle's file owner (game uid vs. Shizuku's uid) can flag it as modded without hashing - candidate for a "scan for currently-modded files" feature. See `mod-detection-via-ownership` memory. |
| Change tracking + conflict resolution | Designing | `LastChangedAt` and last-known file hashes track changes on both sides; conflicts are shown to the user, who chooses (keep phone / keep Api / keep both as a renamed duplicate). Details still open. See [domain-model.md](domain-model.md), [mobile-app-ui.md](mobile-app-ui.md). |
| Phone storage limits and sync optimization | Deferred | The phone syncs the full library (test library ~6.3 GB); limits, eviction and free-space handling are explicitly left for later (2026-09-25, user). See [mobile-app-ui.md](mobile-app-ui.md). |
| Auth/pairing between devices | Deferred | Currently LAN-presence-is-trust; revisit if the Api is ever exposed beyond a single home network. See [architecture-overview.md](architecture-overview.md). |
| Sync availability when Api's host PC is off | Deferred | Catalog changes made on `DesktopApp` don't reach `MobileApp` until the Api's host PC and the phone are online together - nothing is lost, but it can feel like updates never arrived. Explicitly not being solved now. See [architecture-overview.md](architecture-overview.md)'s "Known limitation" section. |
| Update check ("a newer version is available") | Idea, needed before other people use the apps | All the apps (Api, DesktopApp, MobileApp) should be able to tell the user when a newer version exists, and maybe update by themselves (user, 2026-09-25). The repo is public on GitHub. Proposed: the apps know the commit they were built from and compare it with the commit a moving tag (`release_stable`) points at on GitHub; if they differ, notify (or update). **Only the Api talks to GitHub** (decided 2026-09-25): it checks periodically and remembers the answer, and the DesktopApp and MobileApp ask the Api and compare with their own build commit. Open points: embed the commit id at build time; how an installed app gets the new build (GitHub Releases artifacts for the Api per OS and the Android APK); Android cannot update itself silently (the user has to confirm the install, unless Shizuku installs it); who moves the tag and when. |
| Multi-device MobileApp support | Deferred | Domain model currently assumes exactly one phone; revisit if a second device becomes real. See [domain-model.md](domain-model.md). |

Related: [architecture-overview.md](architecture-overview.md), [domain-model.md](domain-model.md),
[mobile-api-contract.md](mobile-api-contract.md).
