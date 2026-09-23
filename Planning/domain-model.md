# Domain model

Shared model classes that `Api`, `DesktopApp` and `MobileApp` all use. These belong in
`AzurLaneModManager.Core` (all three already reference it, or will), so there's exactly one definition of
"what a mod is" rather than three copies that can drift apart.

## How each project uses them

Not identically - `DesktopApp` has no local database (see [architecture-overview.md](architecture-overview.md)'s
topology), so it only ever uses these classes as DTOs over HTTP. `Api` and `MobileApp` use them both as
DTOs *and* as their SQLite row shape - the same `Mod`/`ModFile` classes double as EF Core entities in each
project's own persistence layer. This works cleanly specifically because `ModFile` never embeds file bytes
(see below): if it did, `MobileApp`'s cache would need a stripped-down variant without a blob column, which
would force a second model. As-is, the same class is a valid row in both the Api's authoritative database
and the MobileApp's local cache.

Core itself stays a plain POCO library - no EF Core attributes, no `DbContext`, no ORM dependency. Each of
`Api` and `MobileApp` owns its own thin persistence layer that maps these shared classes to tables via EF
Core's Fluent API in that project, not in Core. Same separation already used for the Shizuku file-access
interfaces: Core defines the shape, the app-specific project wires it to real storage. Proposed
2026-09-23, not yet implemented.

## Mod

A single importable mod, made of one or more target files.

- `Id` (Guid)
- `Name`
- `Description`
- `Authors` (list of strings) - a mod can credit more than one person (original creator, porter, etc.), so
  this is a list rather than a single string.
- `Source` (optional, free text) - where the mod came from, e.g. a Discord message link or forum post.
  Attribution/reference only, nothing functional depends on it.
- `HasPreviewImage` (bool) - whether a preview image exists for this mod. The image itself is fetched
  separately (see below and [mobile-api-contract.md](mobile-api-contract.md)), same reasoning as `ModFile`
  content: keeps the catalog listing cheap, and a mod without one yet is valid (older/incomplete imports).
- `Category` (free-form string, not a closed enum - see `ModFile` below for why) - e.g. `"live2d"`,
  `"loading-screen"`. Purely for UI grouping/filtering; has no bearing on where a file gets written.
- `CharacterOrShip` (optional, free text - e.g. "Amagi")
- `Tags` (list of strings)
- `ImportedAt`
- `Files` - list of `ModFile`, the files it actually replaces. A mod is rarely just one file: the existing
  scan code already treats a "skin" as a combination of multiple bundles of different types (e.g. a
  `live2d` bundle plus a `spinepainting` one together), see
  `MobileApp/.../FileScanning/Models/BundleInfo.cs`. A future loading-screen mod might replace one or two
  files somewhere else entirely in the game's files.

## ModFile

One target file within a mod.

- `Id` (Guid) - lets a specific file be addressed/downloaded individually (see
  [mobile-api-contract.md](mobile-api-contract.md)) without encoding a path in the URL.
- `TargetPath` - path to the file, **relative to the game's files root** (`GameFilesPath`), e.g.
  `AssetBundles/live2d/tiancheng_cv_2`. A plain relative path rather than the `BundleType` enum +
  `BundleName` pair considered earlier: the user's noted there will be other mod categories later (loading
  screens, etc.) that don't live under `AssetBundles/<one of the 4 known types>/`, and a closed enum would
  need a Core code change for every new one. A path string doesn't - a new mod category is just data.
  `AzurLaneFilePathGuard` already validates writes anywhere under the game's files root, not just the 4
  bundle subdirectories, so nothing on the writer side blocks this.
- `ContentHash` (SHA-256) and `ContentLength` - identify the exact bytes without moving them around just to
  compare. The existing debug tooling already hashes this way; reusing it here is just applying it as an
  identity, not new tech.

Note: the existing `BundleType` enum (`MobileApp.FileScanning.Models.BundleType`) and `BundleInfo` stay
MobileApp-only - they're about *scanning what already exists* under the 4 known `AssetBundles` types today,
a narrower and separate concern from *what a mod's files target*. They don't move to Core and `ModFile`
doesn't depend on them.

`ModFile.Id` is also what the Api uses to store/serve the actual bytes - see
[api.md](api.md)'s "Mod file storage" section. `TargetPath` (where it goes on the phone) and that storage
are deliberately unrelated, which is what lets a 1-file mod (a loading-screen background) and a 3-file mod
(a character skin spanning `live2d` + `shipyardicon` + `painting`) both just be "a `Mod` with a list of
`ModFile`s" - no shape difference between mod categories, see `Category` on `Mod` above.

Actual file bytes are **never** embedded in this metadata - they're fetched separately (see
[mobile-api-contract.md](mobile-api-contract.md)), since a mod's files can be tens of megabytes and the
catalog listing needs to stay cheap to fetch.

## Preview image

Not a `ModFile` - it's never written to the game, so it doesn't belong in `Mod.Files`. One image per `Mod`
(not a list) is enough for now; `Mod.HasPreviewImage` above says whether it exists, and the bytes are
fetched via a dedicated endpoint keyed by the mod's own `Id` (see
[mobile-api-contract.md](mobile-api-contract.md)), stored the same way as mod files in the Api's data
directory (see [api.md](api.md)'s "Mod file storage" section).

## Character catalog (for skin mods)

For skin mods - whether they rework a character's default appearance or an alternate skin - the app should
*know* the character/skin -> bundle-file mapping itself, not just infer it after the fact from whatever
`TargetPath` a particular imported mod happens to declare. Decided 2026-09-23 (user): this needs to be real
reference data.

### Character

- `Id` (Guid)
- `Name` - e.g. "Amagi"
- `Skins` - list of `CharacterSkin`

### CharacterSkin

- `Id` (Guid)
- `CharacterId`
- `Name` - e.g. `"Default"`, `"Throne of Fallen Petals (CV)"`. The base/vanilla appearance is modeled as a
  skin too, not a special case - a mod reworking a character's default look is still "a skin mod for this
  `CharacterSkin`", same shape as an alternate-skin mod.
- `Files` - list of `SkinFile`, the game's own canonical bundle files that make up this skin.

### SkinFile

- `Id` (Guid)
- `TargetPath` - relative to the game's files root, same shape as `ModFile.TargetPath` (e.g.
  `AssetBundles/live2d/tiancheng_cv_2`). This is the reference mapping itself: "this path is Amagi's CV
  skin's live2d bundle", true independent of whether any mod currently touches it.

### The link: `ModFile.SkinFileId`

`ModFile` gains an optional `SkinFileId` (Guid?) - set when that file replaces a known character skin
bundle, null for mods that aren't skins (loading screens, etc.). This is what makes the mapping something
the app *knows*: a skin mod's files point at real `SkinFile` entries, rather than the relationship only
existing implicitly because a mod's own declared `TargetPath` happens to match.

**Open, not decided:** now that `Character` is a real entity, `Mod.CharacterOrShip` as free text sits
oddly next to it (typos, `"Amagi"` vs `"amagi"` not matching, etc.). Natural follow-on is
`Mod.CharacterId: Guid?` instead - resolvable even before every one of a mod's files has a precise
`SkinFileId` link, since populating the skin catalog itself is a separate effort (see
[use-cases-and-epics.md](use-cases-and-epics.md)). Not decided yet, just falls out of this change.

## Install state

**Scope decision: v1 assumes exactly one MobileApp device.** No per-device tracking - install state is a
single flag per mod, not a table keyed by device. Multiple phones discovering the same Api is architecturally
possible later, but designing for it now would be building for a case that doesn't exist yet; revisit if a
second device actually shows up.

- `DesiredInstalled: bool` - what *should* be applied on the device. Set by `DesktopApp` (or `MobileApp`
  itself - "manage mods" isn't an exclusively-desktop action).
- `ActualInstalled: bool`, plus the file hashes actually written - what `MobileApp` has confirmed is really
  on disk, reported back after it reconciles. This is what lets the catalog show "installed" vs. "install
  pending, phone hasn't synced yet" vs. "mismatch", instead of the UI just assuming a desired-state change
  succeeded.

This is a small declarative/reconcile pattern: something sets a desire, `MobileApp` is the only thing that
acts on it (it's the only one that touches real game files), and reports back what actually happened. It's
what lets an install/uninstall be queued from `DesktopApp` while the phone is off the network and get
applied whenever it reconnects - see the sync flow in [mobile-api-contract.md](mobile-api-contract.md).

## Open questions

- What happens when a game update changes a bundle's genuine content - does that invalidate an
  `ActualInstalled: true` state, and how would `MobileApp` even notice without a background rescan? Not
  designed yet.
- Conflict handling if `DesiredInstalled` changes on the Api while `MobileApp` is mid-reconcile - low risk
  given single-device scope and one person driving both ends, but worth a rule once real implementation
  starts (candidate: last write to desired state wins, actual state always reflects the most recently
  completed reconcile).

Related: [architecture-overview.md](architecture-overview.md), [mobile-api-contract.md](mobile-api-contract.md).
