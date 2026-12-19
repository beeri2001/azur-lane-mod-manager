# Domain model

Shared model classes that `Api`, `DesktopApp` and `MobileApp` all use. These belong in
`AzurLaneModManager.Mods` (all three already reference it, or will), so there's exactly one definition of
"what a mod is" rather than three copies that can drift apart.

## How each project uses them

Not identically - `DesktopApp` has no local database (see [architecture-overview.md](architecture-overview.md)'s
topology), so it only ever uses these classes as DTOs over HTTP. `Api` and `MobileApp` use them both as
DTOs *and* as their SQLite row shape - the same `Mod`/`ModFile` classes double as EF Core entities in each
project's own persistence layer. This works cleanly specifically because `ModFile` never embeds file bytes
(see below): if it did, `MobileApp`'s cache would need a stripped-down variant without a blob column, which
would force a second model. As-is, the same class is a valid row in both the Api's authoritative database
and the MobileApp's local cache.

Mods itself stays a plain POCO library - no EF Core attributes, no `DbContext`, no ORM dependency. The
persistence layer that maps these shared classes to tables via EF Core's Fluent API is a project of its own,
not in Mods. Same separation already used for the Shizuku file-access interfaces: AzurLaneFiles defines the
shape, the app-specific project wires it to real storage.

**Built 2026-09-25:** the models are in `AzurLaneModManager.Mods` (`Mod`, `ModFile`, `ModInstallState`,
`ModInstallStatus`; in Core until 2026-10-07). The phone's persistence is its own
project, `AzurLaneModManager.Mods.Data` (plain `net11.0`, EF Core + SQLite): `ModCatalogDbContext` holds the
Fluent mapping, `ModCatalogStore` the reads/writes of the mods, and (since 2026-09-26) `ModDraftStore` those of the drafts;
both work through `ModCatalogDatabase`, which creates the database on first use and checks its schema version. It started as a phone-only project and was moved to the repo
root and renamed on 2026-09-25 (user's choice) so the Api and the phone share one mapping and the two databases
cannot drift apart; both apps register it with `AddModCatalog(<db file>)`. Choices made while building it:
- The install state is a separate class, referenced from `Mod.InstallState` (one per mod). It stores a `Status`
  of `NotInstalled` / `Installed` / `Installing` / `Uninstalling` / `BrokenInstall` / `NoLongerApplied` (an earlier
  `DesiredInstalled` field and a derived "Pending" status were removed 2026-09-27: nothing ever read them once the
  install state became phone-only and atomic, see decision 1 below), and since 2026-10-22 the files the last install
  wrote into the game (`InstalledModFile`: path, hash, length; schema version 7).
- Timestamps are `DateTime` in UTC (the SQLite provider can't order by `DateTimeOffset`). `Mod.Revision` exists
  for the Api's conflict counter.
- The catalog is migrated (EF Core migrations, in `Mods.Data/Migrations`, since 2026-11-06): a database of an older
  build is brought up to date, on the Api and on the phone, so the phone keeps its install state through an update
  ([Backlog/keep-install-state-across-schema-changes.md](Backlog/keep-install-state-across-schema-changes.md)). A
  change to its tables needs a migration (`dotnet ef migrations add <Name> --project Shared/AzurLaneModManager.Mods.Data`,
  with the repository's local `dotnet-ef` tool); the tests fail on a model change without one. Every database of the
  apps goes through the shared `AzurLaneModManager.Databases` (`SqliteDatabase<TContext>`, which `ModCatalogDatabase`
  derives from): the kinds are kept together in `DatabaseSchemas`, and the SQLite header records the kind as its
  `application_id` and a version as its `user_version`. A file of another kind is never touched, only refused, so a
  setting that points one app at another's database cannot cost it. A database is either migrated (the catalog, the
  desktop app's failed uploads) or recreated empty when its version changes (the ship and character catalogs, copies of
  fetched data), as `SchemaChangeHandling` says. A migrated database adopts a file of the last version before its migrations
  (catalog 10, failed uploads 11) as having had the first one, and refuses an older file and one with migrations the
  build does not know. A refused file is left as it is and every open of it throws a `DatabaseRefusedException` with
  its `DatabaseRefusal` (another kind, older than the migrations, migrated by a newer build), which the apps turn into
  what they show: the Api answers 503, the phone's home page says why on the library line, and the desktop app's failure
  dialog says so. Before it migrates a file, it copies it to `<file>.bak` next to it (SQLite's backup, so what the
  write-ahead log holds is in it too), so a migration that was cut off or lost data can be undone by hand; the next
  migration replaces that copy. A recreated database's tests record a fingerprint of its tables (EF's create script) with its
  version, and fail when the tables change without a new version.
- The phone's sync markers (synced revision, has-local-changes) are not modeled yet; they belong to the sync work.
- **Drafts (2026-09-26):** a mod that is still being uploaded is a `ModDraft` (with `ModDraftFile`s, whose hash and length
  stay empty until the file has arrived), kept in its own tables in the same database. `Mod` and `ModDraft` both derive from
  the abstract `ModMetadata` (id, imported-at, and the details), so the
  description exists once.
  The details (name, description, authors, source, category, sub-category, ships) are the abstract `ModDetails` (since 2026-11-06), which `ModMetadata`, `ModDraftStart`, `ModEditStart` and `ModMetadataFile` extend; `CopyDetailsFrom` copies them from one to another.
  It is not part of EF Core's model, which puts its columns last; tables created before keep their order, which makes no difference, as columns are found by name.
  The base is mapped as table per concrete type and has no set of its own; deriving `ModDraft` from
  `Mod` itself would make every query for mods return drafts too, because EF queries cover the whole hierarchy whatever the
  tables are. Committing turns a draft into a `Mod` with the same id in one transaction (`ModDraftStore.CommitDraftAsync`, the only place
  where the two stores meet; see [api.md](api.md)). This was
  schema version 3; the phone gets the (empty) drafts tables too, because it shares the context.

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
- `HasCardImage` (bool) - whether a card image exists: the card's part of the preview as a small square image of its
  own, which the libraries' cards show instead of the whole preview (see "Preview image" below). Only with a preview.
- `PreviewPlacement` (`ModPreviewPlacement`) - how the preview is placed: the card's centre point and zoom, and the
  details page's zoom (see "Preview image" below). Stored as columns of the mod's own row.
- `Category` (free-form string, not a closed enum - see `ModFile` below for why) - the in-game kind of mod:
  `"skin"`, `"character-painting"` (a painting of a character that is not a ship, such as TB, Navi or the Explorer; its
  files go where a skin's go; `"story-painting"` until 2026-11-15), `"loading-screen"`, `"login-screen"` or `"faction-loading-screen"` (a faction's loading screen, which the game shows
  while it starts, since 2026-12-09). Purely for
  UI grouping/filtering; has no bearing on where a file gets written.
- `SubCategory` (optional, free-form string) - narrows the category; for skins and character paintings it is how the
  painting is animated: `"static"`, `"dynamic"` or `"live2d"`. Empty for loading, login and faction loading screens.
- `ShipOrCharacterIds` (list of the game's ids of ships or characters, see "Ships" below; `ShipIds` until 2026-11-15) -
  the ships or characters the mod is for, each once: exactly one ship for a skin (the import review insists on it), any
  number for other mods (the ships a loading screen shows, the character of a character painting). A character that is
  no ship has an id no ship has, so the id alone says which. The names come from the ships and characters of the app
  that shows them: English, else Japanese, else "#30311".
- No tags since 2026-11-14 (user): the type, the subtype and the ships, all worked out from the files, already say
  what tags were added for; a migration dropped the column, and a metadata file that still lists tags is read without
  them.
- `ImportedAt`
- `LastChangedAt` (UTC timestamp) - when the mod's metadata or files last changed, on whichever side made the
  change. Decided 2026-09-25 (user); see "Change tracking and conflicts" below.
- `Files` - list of `ModFile`, the files it actually replaces. A mod is rarely just one file: a "skin" is a
  combination of multiple bundles of different types (e.g. a `live2d` bundle plus a `spinepainting` one together).
  A future loading-screen mod might replace one or two files somewhere else entirely in the game's files.
- `UnusedFiles` - list of `ModUnusedFile`, the files that came with the mod but are never installed (see "Unused
  files" below).

## ModFile

One target file within a mod.

- `Id` (Guid) - lets a specific file be addressed/downloaded individually (see
  [mobile-api-contract.md](mobile-api-contract.md)) without encoding a path in the URL.
- `TargetPath` - path to the file, **relative to the game's files root** (`GameFilesPath`), e.g.
  `AssetBundles/live2d/tiancheng_cv_2`. A plain relative path rather than the `BundleType` enum +
  `BundleName` pair considered earlier: the user's noted there will be other mod categories later (loading
  screens, etc.) that don't live under `AssetBundles/<one of the 4 known types>/`, and a closed enum would
  need a Mods code change for every new one. A path string doesn't - a new mod category is just data.
  `AzurLaneFilePathGuard` already validates writes anywhere under the game's files root, not just the 4
  bundle subdirectories, so nothing on the writer side blocks this.
- `ContentHash` (SHA-256) and `ContentLength` - identify the exact bytes without moving them around just to
  compare. The existing debug tooling already hashes this way; reusing it here is just applying it as an
  identity, not new tech.

Note: the old game file scanner's `BundleType` enum and `BundleInfo` were about *scanning what already exists* under
the 4 known `AssetBundles` types, a narrower and separate concern from *what a mod's files target*; `ModFile` never
depended on them. The scanner was removed with the `MobileApp.Prototyping` project on 2026-10-13 and is in the git
history (last in `be8e6f2`) should a scan of the game's files be built later.

`ModFile.Id` is also what the Api uses to store/serve the actual bytes - see
[api.md](api.md)'s "Mod file storage" section. `TargetPath` (where it goes on the phone) and that storage
are deliberately unrelated, which is what lets a 1-file mod (a loading-screen background) and a 3-file mod
(a character skin spanning `live2d` + `shipyardicon` + `painting`) both just be "a `Mod` with a list of
`ModFile`s" - no shape difference between mod categories, see `Category` on `Mod` above.

Actual file bytes are **never** embedded in this metadata - they're fetched separately (see
[mobile-api-contract.md](mobile-api-contract.md)), since a mod's files can be tens of megabytes and the
catalog listing needs to stay cheap to fetch.

## Unused files

Built 2026-10-28 (mod catalog schema 10; see
[Backlog/export-and-import-own-format.md](Backlog/export-and-import-own-format.md)): a `ModUnusedFile` is a file that
came with a mod but is never written to the game, such as a note, another image, an archive, or a bundle the mod cannot
use. It is kept so an export gives back everything the mod came with. It has an `Id`, its `Path` inside the mod's
directory as it came (`notes/readme.txt`), and its `ContentHash` and `ContentLength`. A draft announces them as
`ModDraftUnusedFile`s, which have no hash and length until they have arrived, as a `ModDraftFile` has none.

## Preview image

Not a `ModFile` - it's never written to the game, so it doesn't belong in `Mod.Files`. One image per `Mod`
(not a list) is enough for now; `Mod.HasPreviewImage` above says whether it exists, and the bytes are
fetched via a dedicated endpoint keyed by the mod's own `Id` (see
[mobile-api-contract.md](mobile-api-contract.md)), stored the same way as mod files in the Api's data
directory (see [api.md](api.md)'s "Mod file storage" section).

**Placement and the card image** (2026-10-20, set in the desktop app's preview editor, see
[Backlog/preview-image-display-settings.md](Backlog/preview-image-display-settings.md)): `ModPreviewPlacement` holds
the card's centre point (`CardCenterX`, `CardCenterY`, fractions of the image from 0 to 1) and zoom (`CardZoom`), and
the details page's zoom (`DetailsZoom`); a zoom goes up to 5, and down from 1 (the image just fills its frame) to the
zoom at which the whole image fits the frame, centred with empty edges (stored down to 0.2, see
[Backlog/preview-zoom-below-one.md](Backlog/preview-zoom-below-one.md)). Until the user sets them, the image is centred
at a zoom of 1. The card's frame is the same square everywhere, so its part of the image is
also kept as a small image of its own, the card image (`card.<extension>` next to the preview), which the cards show
instead of decoding the full-size preview. The placement and the card image belong to the preview: a new preview starts
centred, and its old card image goes.

## Ships (for skin mods)

For skin mods - whether they rework a ship's default appearance or an alternate skin - the app should *know* the
game's ships and skins itself, not just infer them from whatever `TargetPath` an imported mod happens to declare.
Decided 2026-09-23 (user): this needs to be real reference data.

The first draft (`Character`, `CharacterSkin` and `SkinFile` with Guid ids, in the mod catalog, and an optional
`ModFile.SkinFileId`) was never filled, and was removed on 2026-10-23 (catalog schema 8): the ships are reference data
that is replaced as a whole when the game adds ships, so they get a database of their own, keyed by the game's own ids
([Backlog/ships-reference-data.md](Backlog/ships-reference-data.md)).

Built 2026-10-23 (`AzurLaneModManager.Ships`, see [api.md](api.md), "Ship catalog"):

- `Ship`: the game's id (its ship group, such as 30311 for Takao), `EnglishName`, `JapaneseName` (either may be missing
  for a ship not on that server) and `Skins`. A variant such as Amagi (CV) is a ship of its own.
- `ShipSkin`: the game's id (such as 303114), `ShipId`, `PaintingKey` (the name the game's bundles use, such as
  `gaoxiong_4`; unique), `Kind` (`ShipSkinKind`: `Default`, `Skin`, `Oath`, `Retrofit`, and `Unknown` for a kind of newer data the build does not know), `EnglishName`, `JapaneseName`,
  `Features` (`ShipSkinFeature`: what the game says the skin has, such as `Live2D` or `DualForm`) and `MainPaintingKey`
  (on the second key of a skin the game lists under two keys, such as a Dual-Form skin), and `HasSpineOffset` (the sign of a
  Spine painting on a skin the game gives no features, see `FetchableResources/ships.json.shape.md`). The default look is a skin too, and so is a retrofit: whether a ship has a retrofit is whether it has a skin of that
  kind.

The game's characters that are not ships (TB, Navi, the Explorer) are reference data of their own since 2026-11-15
(`AzurLaneModManager.Characters`, see [api.md](api.md), "Character catalog"): `Character` (the game's group of its
outfits as its id, names, `MainPaintingKey`), its `CharacterPainting`s (the paintings the game links to it) and its
`CharacterOutfit`s (bought like a ship's skins).

Decided 2026-10-23 (user): a mod refers to its ships by id only (`Mod.ShipIds`, `Mod.ShipOrCharacterIds` since it may
name a character too), in place of the free-text
`CharacterOrShip` it had until then (mod catalog schema 9). The importer finds a skin's ship from its bundles' names (see
[importer.md](importer.md)); a mod refers to a ship, not to one of its skins.

## Mod groups

**Decided 2026-12-18 (user).** A `ModGroup` is a set of mods the user keeps together, kept by the Api and shared by the
apps: an id, a name (a column, so groups can be added later without a schema change), a `ModGroupKind`, whether its mods
may overlap (`AllowsOverlappingMods`), and its `ModGroupMember`s (the mod's id and when it was added). A mod can be in
several groups, at most once in each, and leaves them when it is deleted. The kinds are `Favourites`, a group every
catalog has from the start, and `Custom`, for groups the user will create; for now the apps show only the favourites.

In a group that does not allow overlapping mods, as the favourites, no two mods change the same game file (2026-12-19,
user). Adding a mod that shares a file with a member, or editing a member so that it does, asks the user first; the other
mod then leaves the group.

A group says nothing about what is installed: installing a group installs its mods one by one on the phone, whose install
state stays its own. See [Backlog/mod-groups.md](Backlog/mod-groups.md).

## Change tracking and conflicts

Both the Api and the phone hold a full copy of every mod (see [mobile-api-contract.md](mobile-api-contract.md)),
so either side can end up with a changed version. Decided 2026-09-25 (user):

- **`Mod.LastChangedAt`** says when a mod last changed. A change on the phone is sent to the Api, and a
  change on the Api is synced to the phone.
- **The app has no way to edit a mod from within yet**, but a user could still swap a bundle file inside the
  phone's local mod storage. That is detected through the **last-known hash**: `ModFile.ContentHash` is the
  hash recorded when the file was last synced, and the phone compares it with the hash of the file it
  actually has. A mismatch means "changed locally": `LastChangedAt` is bumped on the phone and the mod is
  pushed to the Api on the next sync.
- **What counts as a change:** only changes to the mod's **metadata** or its **bundle files**. Toggling
  install/uninstall does not count - it is a preference that resolves itself (most recent toggle wins), never
  a conflict. Decided 2026-09-25 (user).
- **`Mod.Id` never changes.** A mod keeps the same `Id` for its whole life on both sides. (This is what makes
  "same mod changed on both sides" detectable, and why "keep both" below has to create a *new* mod.)
- **Conflict** = the same mod changed on both sides since they last synced. It is never resolved silently:
  the user is told and chooses. The choices (decided 2026-09-25, user): keep the phone's version, keep the
  Api's version, or keep both - duplicate one as a new mod (new `Id`, renamed) so the user can consolidate
  later. A mod deleted on one side and changed on the other gets the same three choices, worded for that case
  (for example "keep both" there means restoring the deleted mod). The conflict screen shows what changed on
  each side, not just "conflict" (see [mobile-app-ui.md](mobile-app-ui.md)).
- **Detection uses an Api revision counter** (decided 2026-09-25, user, on my recommendation): timestamps
  alone can't tell "changed on both sides" from "changed on one side", and the PC and phone clocks can
  differ. So the Api has a `Revision` counter bumped on every change to a mod's metadata or files. The phone
  remembers the `Revision` it last synced and whether it has local changes since. Conflict = the Api's
  revision moved past the phone's synced one AND the phone has local changes. `LastChangedAt` stays for
  display and ordering only, and is never compared across the two clocks.

## Install state

**Decided 2026-09-26 (user), superseding the "declarative/reconcile" design below: install state is entirely the
phone's own.** The Api and `DesktopApp` have no say over which mods are installed - no endpoint sets a desire for the
phone to pick up, and the phone reports nothing back. `ModInstallState` still lives in the shared `Mod` model (so the
same `ModCatalogDbContext` mapping works on both the Api and the phone), but only `MobileApp` ever reads or writes it;
the Api's own copy of the table is an unused mapping detail, not a second source of truth. A future move of
`ModInstallState` to a phone-only type is a known possible cleanup, not done yet. The same holds for `SentGameFile`
(2026-11-30): the game files the phone sent to the mod server to import, which only the phone reads and writes.

**Scope decision: v1 assumes exactly one MobileApp device.** No per-device tracking - install state is a
single flag per mod, not a table keyed by device. Multiple phones discovering the same Api is architecturally
possible later, but designing for it now would be building for a case that doesn't exist yet; revisit if a
second device actually shows up.

- `Status: ModInstallStatus` - what the phone has confirmed is really on disk. The only field: an earlier
  `DesiredInstalled` bool (what the phone wanted, tracked separately from `Status`) was removed 2026-09-27 - once
  install state became phone-only and atomic (installing or uninstalling sets everything in one step), nothing ever
  read a "wanted" value that could differ from `Status`.

The states a mod's install can be in on the phone (decided 2026-09-25, user, on my recommendation; `Installing` and
`Uninstalling` added 2026-09-27 while building the installer, so the UI has something to show while a change is in
progress instead of a stale value):
- **Not installed**, **Installed**.
- **Installing**, **Uninstalling** - the phone is writing or deleting the mod's files right now.
- **Broken install** - a multi-file mod where only some files were written (for example a full disk on the
  third file), or an install/removal that was cut short (the app closed mid-way). The user can retry, or revert (delete
  the files that did get written). A single boolean can't express this.
- **No longer applied** - the game updated and replaced a bundle the mod had written. Detected by a cheap
  check (see below), not a full hash scan.
- **Installed - outdated** (built 2026-10-22; not a stored status but worked out by the phone) - the mod is installed,
  but its files changed since (an edit on the Api, brought over by a sync), so the game still has the version that was
  installed. The install state's record of the written files differs from the mod's files by path or hash; an edit of
  only the details does not count. Installing it again takes out the files the edit removed and writes the new version.

- **Deleted from mod server** (built 2026-11-16; a mark next to the status, `IsDeletedOnModServer`) - the mod
  server no longer has the mod, but it may still be in the game. The sync keeps such a mod (with its files and
  pictures) instead of removing it, as uninstalling is the only way to take its files out of the game; uninstalling it
  (also when another mod replaces it) removes it from the phone. See
  [deleted-mod-stays-installed.md](Backlog/deleted-mod-stays-installed.md).

**Detecting a game update (built 2026-09-27, on the phone only):** the size and hash of the mod's file(s) on disk are
compared against what its install wrote (since 2026-10-22 the recorded files, so an edit since does not count as a
game update); a mismatch (or a missing file) means "no longer applied". Run once for
every installed mod whenever the library page opens. (The `mod-detection-via-ownership` memory's idea - telling a
modded file from a genuine one by which uid wrote it - was considered but this is what got built; ownership is still a
useful signal for other purposes, and Azur Lane's own `hashes*.csv` manifest files, found 2026-09-27, are a further
possible source of genuine reference hashes - see the `game-hash-manifest-files` backlog note.)

Installing and uninstalling is otherwise a plain, immediate, phone-local action: the user taps a mod's card, the
installer writes or deletes its files via the Shizuku writer, and updates `Status` as it goes -
see [install-mods-on-the-phone.md](Backlog/install-mods-on-the-phone.md) for the built installer (overlap handling,
uninstall relying on the game's own auto-repair, the UI decisions). No queueing, no reconciling with anything remote.

## Open questions

- How the phone stores the "last synced revision" and "has local changes" markers per mod (part of the local
  cache schema, see [mobile-api-contract.md](mobile-api-contract.md)).
- Whether the ownership check for game updates is reliable enough on its own (caveats in the
  `mod-detection-via-ownership` memory: the game's app user differs per device, and something resetting
  ownership without changing content would fool it).

Related: [architecture-overview.md](architecture-overview.md), [mobile-api-contract.md](mobile-api-contract.md).
