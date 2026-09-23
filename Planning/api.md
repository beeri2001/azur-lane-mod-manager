# Api

## Role

Central mod-catalog service. Owns all data (the database). Both `DesktopApp` and `MobileApp` read and
write through it rather than holding their own independent copies of the truth. See
[architecture-overview.md](architecture-overview.md) for how it fits with the other two projects.

## Current state

`AzurLaneModManager.Api` is a bare ASP.NET Core minimal API (`net10.0-windows10.0.19041.0`) with a single
`GET /` endpoint returning `AppIdentity.Name`. No database, no real endpoints yet - scaffold only.

## Responsibilities (target)

- Own and serve the mod catalog: metadata in SQLite, plus the actual mod files themselves (on disk under
  the Api's control) - see [domain-model.md](domain-model.md) for the entities and
  [mobile-api-contract.md](mobile-api-contract.md) for the endpoints.
- Advertise itself on the local network via mDNS/DNS-SD so the MobileApp can discover it automatically.
- Serve both clients over the same API surface - no separate desktop/mobile-specific endpoints unless a
  real need for that split shows up.

## Database

SQLite, single file. Decided 2026-09-23 (user): easy to manage, fast enough at this scale (one catalog,
a handful of clients at most). Holds `Mod`/`ModFile` metadata only - never the file bytes themselves.

## Mod file storage

When `DesktopApp` imports a mod, it uploads each file's bytes to the Api, which stores them in its own data
directory - a flat store keyed by `ModFile.Id` (e.g. `<data dir>/ModLibrary/{fileId}`), not by the file's
in-game `TargetPath` or any mirror of the `AL Mods` folder layout. Reasons: `ModFile.Id` is already unique
and stable, a flat layout needs no path-sanitization of user-supplied mod names, and it keeps "where a file
is stored" and "where it's written on the phone" (`TargetPath`) fully decoupled - exactly the separation
that makes new mod categories (loading screens, etc.) not need any code change, see
[domain-model.md](domain-model.md). Clients never see this physical path - they only ever use
`GET /mods/{modId}/files/{fileId}` (see [mobile-api-contract.md](mobile-api-contract.md)).

Preview images (see [domain-model.md](domain-model.md)) are stored the same way, keyed by the mod's own
`Id` instead of a `ModFile.Id` (e.g. `<data dir>/PreviewImages/{modId}`), since there's at most one per mod.

Proposed 2026-09-23, not yet implemented.

## Open questions

- Process model: does the Api run as a background/tray service that starts independently of the
  DesktopApp, or does the DesktopApp launch/own the Api process?
- Versioning/migration story for the catalog schema once it exists.
- Whether the Api computes `ContentHash` itself on upload (authoritative) or trusts a client-supplied hash
  and just verifies it - leaning authoritative (Api always hashes what it actually stored) but not decided.
