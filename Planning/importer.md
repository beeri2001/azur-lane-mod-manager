# The importer: recognizing mods in any directory

Design for the new importer ([backlog item](Backlog/importer-format-detection.md)). Status: **built: `ImportPlanner`
(2026-10-04); the old formats are gone and the test import command uses the planner (2026-10-06); the DesktopApp's
import screen is next** ([the tests](Tasks/importer-tests.md), [the implementation](Tasks/importer-implementation.md)).
It replaced choosing one format per directory (`IModFolderFormat`, `import <format> <directory>`) with an importer that
works out by itself what a directory holds.

**Where it runs:** on the user's PC, in the DesktopApp, not in the Api. It lives in the `AzurLaneModManager.Importing`
library (plain .NET, no UI, no Api code). The DesktopApp reads a directory with it, shows the plan for review, and uploads
the accepted mods through the Api's draft endpoints ([import-and-remove-through-the-api.md](Backlog/import-and-remove-through-the-api.md)).
The Api never reads a directory of mods. Until the review screen exists, test catalogs are built with the `import`
command of `AzurLaneModManager.Api.PrototypingApp`, which imports what the planner proposes, except the mods that need a
review (see [api.md](api.md), "Importing mods for testing").

Each proposed mod carries the `ModDraftStart` (Mods) that will be sent to `POST /mods/{modId}/draft`, so the plan, the review
screen and the upload all work on the same object.

**The review screen must validate thoroughly** (user, 2026-09-29): the DesktopApp only lets the user accept a mod when
everything is filled in correctly. Every file needs a known game directory, the name must not be empty or used twice in the
plan or already in the catalog, and the category and subcategory must be valid values. Invalid mods and open review
reasons must be dealt with before uploading. The planner only proposes; the review screen is where it is checked.

## Why

Downloaded mods come in many layouts, and one download often mixes several. A survey of the user's library on
2026-09-29 found these layouts; about 23,000 files, of which 19,700 are bundles (no extension) and 3,500 PNG images:

| Layout | Example from the library | How common |
|---|---|---|
| **A. Mod directory with game directories**: `<mod>/<game directory>/<bundles>`, often a preview image in the mod directory | almost all of `AL Modpack` and `minori`, all of `Download 2026-09-16` | about 95% |
| **B. Variants**: `<mod>/<variant>/<game directory>/...` with variant directories such as `v1`, `V2`, `CNJP`, `a`, `b`; sometimes next to game directories of the mod itself | `Amagi Red Kite Respite V2`, `Massachusetts Party Dress`, `Ibuki Default` (root plus `CNJP`) | about 30 |
| **C. A loose game directory in a mod-pack**, holding bundles of several ships, sometimes with extra words in its name | `live2d/`, `spinepainting -New5/`, `loadingbg (don't know)/` | about 10 |
| **D. A merged dump**: one directory with every game directory, holding many ships mixed together | `everytrhing [live2d] [dynamic]` (1,920 files) | 1 |
| **E. Loose bundles** with no game directory around them | `Small Files/<date>/bg_10`, `beianpudunii_2` at a mod-pack's root | about 7 |
| **F. Mod-packs inside mod-packs**, any depth | `Jan, Feb and Mar 2026/Shipgirls/<53 mods>`, `New directory/<mod>` | several |
| **G. Things that are not part of a mod** | preview-only directories, `Texture2D/*.png` (sprites extracted from a bundle), `.txt` and `.ini` notes, `.rar`/`.7z` archives, `.ys` files, screenshots such as `x-CAB-....png`, empty directories | throughout |
| **H. Misspelled game directories** | `shipyardicom`, `pantingface` (and `Painting`, which only differs in case) | about 5 |

## Decisions (user, 2026-09-29)

1. **Variants become separate mods**, named `<mod> (<variant directory>)`, for example `Massachusetts Party Dress (v1)`.
   Only one can be installed at a time; the existing conflict check on install already enforces that. Grouping them is
   for later ([mod-groups.md](Backlog/mod-groups.md)).
2. **Dumps are split per ship**: bundles are grouped by their base name (see "Bundle names" below), one proposed mod per
   group, marked for review because the names are game codes, not readable names.
3. **Loose bundles**: every loose bundle is proposed with its game directory unknown, and the user picks it when
   reviewing the import. (Changed 2026-10-04 by the user: no name patterns such as `bg_*` or `login*`, since a pattern
   per bundle type does not scale; once there is a way to recognize loose bundles correctly, that is used instead.)
   A loose bundle's mod is named after the file alone (`bg_10`). Only when two proposals in one plan would get the same
   name, both get their directory's name added: `login (2026-09-19)` and `login (2026-09-24)`. Whether a name is already
   in the catalog is not the importer's concern; the DesktopApp checks it during the review, and the draft endpoint
   refuses it anyway (409).
4. **Misspelled game directories stay invalid**: letter case is ignored (`Painting` is `painting`), anything else that is
   not a known game directory makes that mod invalid; the rest of the mod-pack is still imported (today's rule).
5. The importer only **proposes**: it returns an import plan (the proposed mods plus findings). Uploading is a separate
   step, after the user has reviewed the plan (in the desktop app later). It reads names and sizes, never file contents
   (except a mod in the suite's own format: its metadata file, and its listed files for their hashes), and never
   changes anything on disk.

## How it works

1. **One walk** over the chosen directory, or a single chosen file, records every file with what kind it is: bundle (no extension, not
   empty), image (`.png`, `.jpg`, `.jpeg`, `.webp`), note (`.txt`, `.ini`, `.md`), archive (`.rar`, `.7z`, `.zip`), or
   other.
2. **Recognizers** look at a directory and either claim it, turning it into proposed mods and findings, or pass. They are
   tried from the most specific to the most general. A directory no recognizer claims is searched further, so mod-packs inside
   mod-packs (F) need nothing special. The recognizers are internal: only the plan is public, so they can change freely.
   - *Mod directory* (A): the directory's subdirectories are game directories (ignoring case), plus possibly variant directories.
   - *Variants* (B): subdirectories that each look like a mod directory, with names that are variant names (`v1`, `V2`,
     `v2 pubes`, `CNJP`, `a`, `b`, ...) rather than mod names. Game directories directly in the mod directory are the base
     variant, named after the mod alone.
   - *Loose game directory* (C): a directory whose name starts with a game directory name (`spinepainting -New5`) and holds
     bundles. Its subdirectories follow the rules of a mod directory (user, 2026-10-04): one without bundles gets an
     issue of its own, one with bundles makes the loose game directory invalid. Loose game directories side by side in one directory are taken together and split by base name across all of
     them (user, 2026-10-02), so a mod-pack sorted per game directory (`live2d/amagi_cv`, `shipyardicon/amagi_cv`,
     `paintingface/amagi_cv`) gives one mod per skin, even when other mods sit next to those directories. Such a mod's
     source path is the directory that holds the game directories.
   - *Merged dump* (D): a mod directory whose bundles have more than one base name.
   - *Loose bundle* (E): a bundle file that is not inside a game directory.
3. **Every file is accounted for**: it is in a proposed mod, or it has a finding (ignored with a reason, or not
   recognized). Nothing disappears silently.
4. **The plan** lists the proposed mods and the findings. A finding carries a path and a reason as an enum value, never
   display text; the app that shows the plan decides the words (see `CLAUDE.md`).

### Bundle names (for splitting dumps)

A bundle's name is `<ship code>[_<skin>]` followed by endings for the parts of one skin. The base name is the name with
these part endings removed from the end, repeatedly: `_n`, `_tex`, `_rw`, `_hx`, `_bj`, `_bj<number>`, `_res`,
`_shophx`, `-mesh`. Examples: `zengkehaijunshangjiang_2_n_rw_hx_tex`, `zengkehaijunshangjiang_2_hx` and
`zengkehaijunshangjiang_2` all have the base `zengkehaijunshangjiang_2`; `aersasi_bj1_tex` has `aersasi`;
`hemuhao_2_res` has `hemuhao_2`. Endings such as `_h`, `_g`, `_alter`, `_idol`, `_doa`, `_tolove`, `_cv_2` are skins
of their own and stay in the base (`mingshi_h_tex` has the base `mingshi_h`).

### Other rules carried over from today

- Mod name: the directory name without trailing `[tags]`. Those tags are not used (user, 2026-10-03/04): a directory name
  says nothing reliable about the files.
- Category and subcategory, from the bundles only, by the game directory each bundle goes to (not the name of the directory
  it was imported from): all in `loadingbg` make a `loading-screen` mod, or `login-screen` when the name or a file
  starts with `login`; otherwise a skin: `live2d` with a live2d bundle, `dynamic` with a spinepainting bundle, else
  `static`.
- Tags, from the bundles in the same way (user, 2026-10-04): `live2d` with a live2d bundle, `dynamic` with a
  spinepainting bundle, both when it has both, none otherwise. Split mods get them too, from their own bundles.
- Ship: the part of the mod name before ` - `, when there is one.
- Preview: in the mod (or variant) directory, the largest image file, whatever its name (since 2026-10-13; before
  that an image named `p`, `preview` or `*-pic` won, otherwise the smallest). Many mods come with a small `p.png` next
  to the full-size artwork, and the mod details page wants the full one
  ([import-full-size-preview.md](Backlog/import-full-size-preview.md)). A variant without an image of its own uses
  the mod directory's. Other images are ignored (finding: not the preview).
- Known game directories: the allow-list in AzurLaneFiles' `AzurLaneFileConstants.BundleDirectories` (`live2d`, `painting`,
  `paintingface`, `paintings`, `shipyardicon`, `spinepainting`, `loadingbg`, `herohrzicon`, `squareicon`, `storyicon`),
  compared ignoring case.

### Code structure (2026-10-04)

`AzurLaneModManager.Importing`, one namespace per directory. The functional directories hold only what does the work;
all models are under `Models/`, in a subdirectory named after the part that uses them (user, 2026-10-04: models mixed
in with the functionality make it hard to read what each part does):

- `Planning/`: `ImportPlanner`, the entry point.
- `Scanning/`: `DirectoryScanner`, the one walk over the disk.
- `Recognizers/`: one class per layout behind `IDirectoryRecognizer`, tried in order on each directory.
- `Readers/`: `ModDirectoryReader`, which the mod-directory recognizers share: it chooses the preview and reports what
  is left over in a mod directory.
- `Rules/`: the name rules, as internal static classes behind `ImportPlanner`: `BundleNameRules` (base names), `ModNameRules` (name, ship, variant
  names), `ModCategoryRules` (category, subcategory and tags from the bundles; how a skin is animated is
  `SkinAnimationClassifier` in Mods, which the desktop app's review and mod details use too when a mod becomes a skin).
- `Building/`: `ImportPlanBuilder` (collects mods and issues, settles names, sorts).
- `Models/Planning/`: the public shape: `ImportPlan`, `ProposedMod`, `ProposedFile`, `ImportIssue` and the enums.
  `ProposedMod.Factory` (internal) creates the proposed mods and their drafts, also the ones split off a dump or loose
  game directories.
- `Models/Scanning/`: `ScannedDirectory`, `ScannedFile` and `FileKind`.
- `Models/Recognizers/`: `DirectoryClaim` (what of one directory is claimed), `ModDirectoryShape` (a directory read as
  a mod directory) and `ModDirectoryProblem`.
- `Reviewing/` (2026-10-17): `ImportReviewValidator`, the checks of the review screen before anything is uploaded
  (see "The review" below).
- `Models/Reviewing/`: `ReviewedMod` (a proposed mod as the user reviews it: it edits the proposal's own
  `ModDraftStart`, no copy of its fields), `ModReviewProblem` and `ModReviewState`.
- `ImportingConstants`: the importer's own names (file extensions, preview names, the login screen prefix). The game's names
  and the category values are shared through AzurLaneFiles and Mods: `AzurLaneFileConstants`, `KnownGameDirectories` and `ModConstants`.

The services (the scanner, the recognizers, `ModDirectoryReader`) are instances; `ImportPlanner` creates them and
passes each what it needs. A single chosen file goes through the same recognizers, as the only file of the
directory that holds it. The directory the planner is pointed at is planned without the directory-without-bundles
recognizer, so it never gets that issue itself.

## The review (2026-10-17)

The desktop app's review screen works on a `ReviewedMod` per proposed mod. The user edits the proposal's draft (name,
ship, category, subcategory), leaves a mod out, picks the game directory of a loose bundle (`ChooseGameDirectory`: the
files get their game paths, and the draft gets the category, subcategory and tags `ModCategoryRules` gives, so
`loadingbg` suggests a loading screen, or a login screen for a `login` name, and the user can still change it), and
ticks a mod split from a dump as checked (user, 2026-10-17: a "Checked" tick, with a way to tick all at once; called "Approved" since 2026-10-20).

`ImportReviewValidator` names each problem of a mod that is imported (`ModReviewProblem`): no name, a name used twice
among the imported mods or taken on the mod server (by a mod in its library or an unfinished upload, which it refuses
too; surrounding spaces and letter case ignored, so the library never holds two mods told apart only by case), a category that is missing or unknown, a skin without one of the
skin subcategories or another category with one, a file without a game directory, a file that is not a Unity bundle
(since 2026-10-21: the review checks each file's first bytes in the background when it opens, `UnityBundleSignatureChecker`,
and marks the mod with `ReviewedMod.MarkNotBundles`), and a split mod not checked yet.
The rules of the metadata itself (the name, the known categories and subcategories, and how names are compared) are
`ModMetadataValidator` in Mods since 2026-10-18 (`ModMetadataProblem`), so the editing of a mod in the desktop app
checks them the same way; `ImportReviewValidator` adds what only an import has.
From the problems, a mod is ready, to check (only not checked yet), invalid, or left out (`ModReviewState`). Only ready
mods are uploaded; `TrimDraft` leaves the spaces around the name and the ship out before a draft is sent.

## Test scenarios

Each scenario is a small directory tree the tests generate in a temporary directory (file contents are a few bytes; images
only need the right extension and a size), and the plan it must give. They are modelled on the real layouts above.

**Single mods**
1. *One game directory*: `Amagi(CV) - Throne of Fallen Petals Mod [live2d]/live2d/tiancheng_cv_2` gives one mod
   `Amagi(CV) - Throne of Fallen Petals Mod`, skin, live2d, tag `live2d`, ship `Amagi(CV)`, target
   `AssetBundles/live2d/tiancheng_cv_2`. The same when the planner is pointed at the mod directory itself instead of its
   parent.
2. *Several bundles and game directories*: `Littorio Office Lady/` with `painting/` (4 bundles), `paintingface/lituoliao_5`,
   `shipyardicon/lituoliao_5`, an image `lituoliao_5_rw-pic.png` and a smaller image `00426-6355932.png` gives one
   static skin with 6 files; the larger image is the preview, the other image is ignored.
3. *Dynamic without a tag*: a mod with `painting/` and `spinepainting/` gives a dynamic skin.
4. *A loose bundle*: pointed at the file `bg_10`, `login` or `beianpudunii_2`: a mod named after the file, with its game
   directory and category unknown (marked for review).

**Mod-packs in one layout**
5. *A mod-pack of mod directories*: three mod directories like scenario 1 plus an empty directory: three mods, and a finding for the
   empty directory.
6. *A mod-pack inside a mod-pack*: `Jan 2026/Shipgirls/<two mod directories>` plus `Jan 2026/Read me.txt`: two mods, the readme
   ignored as a note.
7. *Loose backgrounds by date* (the real `Small Files` layout): `Small Files/2026-09-19/bg_10`,
   `Small Files/2026-09-19/login`, `Small Files/2026-09-24/login` (different content) and
   `Small Files/2026-09-27/login_260924`: four mods, `bg_10`, `login (2026-09-19)`, `login (2026-09-24)` and
   `login_260924`, each with its game directory and category unknown (marked for review).

**Mod-packs mixing layouts**
8. One mod-pack with a mod directory (A), a mod with variants (B), a loose game directory `live2d/` with bundles of two ships (C),
   a loose bundle at the root (E), a nested mod-pack (F), and a readme: every part gives what its own scenario gives, all in
   one plan.

**Variants**
9. `Massachusetts Party Dress/v1/` and `/v2/`, each with `painting/` and its own `-pic.png`, plus a root image: two mods,
   `... (v1)` and `... (v2)`, each with its own preview.
10. `Ibuki Default/` with `painting/`, `shipyardicon/` and a subdirectory `CNJP/painting/`: two mods, `Ibuki Default` and
    `Ibuki Default (CNJP)`; the second has no preview of its own and uses the root's.

**Dumps**
11. *Loose game directory with extra words*: `spinepainting -New5/jianye_5` and `jianye_5_res`: one dynamic mod with base
    name `jianye_5`, marked for review; `loadingbg (don't know)/login`: a login-screen mod.
12. *Merged dump*: `everything [live2d] [dynamic]/` with `painting/` holding the parts of two ships (`aerbien_4`,
    `aerbien_4_n`, `aerbien_4_tex`, `shi_2`, `shi_2_rw_tex`), `live2d/shi_2`, and `loadingbg/login_0227`: three mods
    (`aerbien_4`, `shi_2` with its live2d bundle as a live2d skin, and a login screen), all marked as split from a dump.
13. *Base names*: the examples under "Bundle names" split as described (a unit-level check of the name rule).

**Things that are not part of a mod**
14. `Chapayev Default/paintingface/Texture2D/1.png ... 6.png` is reported as a directory without bundles, and the mod still
    imports (no special case for `Texture2D`: any directory without bundles inside a game directory is treated this way);
    a `.txt` inside a game directory is ignored as a note; a screenshot `x-CAB-<hash>.png` inside `shipyardicon` is
    ignored.
15. A `.rar` in a mod directory is reported as an archive that is not read, and the rest of the mod imports.
16. A `.ys` file in `shipyardicon` is reported as not recognized; a mod left without bundles gets a finding instead of
    becoming a mod.
17. A directory with only images (`Navi Sprites/`) gives no mod, and a finding.

**Invalid**
18. `Jean Bart Party Dress/shipyardicom/x` next to a correct `painting/`: the mod is invalid (unknown game directory
    `shipyardicom`), the rest of the mod-pack still imports. `Painting/` (different case) is fine.
19. A game directory holding a subdirectory with bundles (`painting/extra/x`): the mod is invalid.

**Plan-wide**
20. Two proposed mod directories with the same name (the same mod in two mod-packs): both are in the plan, each marked for
    review because the name is not unique (the Api refuses a second mod with the same name). Loose bundles never get
    this mark: they get their directory's name added instead (scenario 7).
21. An empty directory gives an empty plan; a directory or file that does not exist throws (`DirectoryNotFoundException` or
    `FileNotFoundException`).
22. Every file of every scenario appears exactly once: in a mod or in a finding.
23. Planning changes nothing on disk (the files, sizes and write times are the same before and after).

**Mod-packs sorted per game directory** (user, 2026-10-02)
24. A directory holding only game directories, `live2d/`, `shipyardicon/` and `paintingface/`: with the bundles of one skin it
    is a mod directory (one mod, named after the directory); with two skins it is a merged dump (one mod per skin, each with
    its bundles from all three game directories).
25. The same three game directories with two skins, next to a regular mod directory: the regular mod, plus one mod per skin
    with its bundles from all three game directories (loose game directories, taken together).

### Settled while writing the tests (user, 2026-10-02)

- **Issue kinds:** `Ignored` for a note, a non-primary preview, an image in a game directory and an empty directory;
  `NotRecognized` for an archive, a file of an unknown kind and a directory without bundles; `Invalid` for an unknown game
  directory and a directory with bundles inside a game directory.
- **Directories inside a mod directory are judged by what they hold, never by their name** (user, 2026-10-04): no special case
  for `Texture2D`, which is what one mod-pack maker chose, not a standard. A directory without bundles, next to the game
  directories or inside one, gets a `NoBundles` issue and the mod still imports. A directory with bundles that is not a game
  directory (next to the game directories, or inside one) makes the mod invalid, for now; the import screen may later let the
  user resolve it, and this may be redesigned then.
- **An invalid mod** gets one issue on its mod directory, covering all its files. `Detail` is the unknown game directory's
  name (`shipyardicom`), or the path of the directory inside the game directory, relative to the mod directory
  (`painting/extra`).
- **A directory whose only files are not bundles** (only a `.ys` file, only images) gets one `NoBundles` issue on the
  directory, and no issue of its own for each file in it.
- **A shared preview:** a variant without an image of its own uses the mod directory's (scenario 10), so one image can be
  the preview of several mods. It counts as accounted for once.
- **Split mods** (dumps and loose game directories) take their category and tags from their own bundles, so
  `everything [live2d] [dynamic]` does not make `aerbien_4` a live2d skin. Every split mod is marked as split from a
  dump, also a login screen from `loadingbg (don't know)`.
- **The base variant** (game directories directly in a mod directory that also has variants) has the layout `Variant`.
- **A loose bundle** has an unknown game directory, an empty category and no subcategory; the review screen requires
  the user to pick the game directory and the category (scenario 4). Since 2026-10-04 this holds for every loose
  bundle, also `bg_*` and `login*` (decision 3).
- **Which game directories are known:** only the ones the importer handles today (the ten in
  `AzurLaneFileConstants.BundleDirectories`), not the game's whole list (user, 2026-10-04). The game has many more, such
  as `loadingbg_hx`, `commonbg`, `paintingsother`, `effect` and `ui` (seen on MuMu, 2026-10-04); some login screens
  also have bundles in `effect/` and `ui/`. Add one once the importer handles it.
- **The source path** of a proposed mod is always a directory: for a loose bundle the directory holding it, also when the
  planner is pointed at the file.
- **An empty directory** given to the planner gives no mods and no issues.
- **A path that does not exist:** `DirectoryNotFoundException` when the directory that should hold it does not exist,
  `FileNotFoundException` when that directory exists but holds nothing with that name.

## Open points

- **To look at later (user, 2026-10-02): scenario 9's root image.** When every variant has a preview of its own, the
  image in the mod directory itself is not used. The tests for now expect an `ImportIssue` with
  `ImportIssueReason.NonPrimaryPreview` for it, but whether that is right (or whether it should, for example, be offered
  as an alternative preview) is still open.
- **The ship (`CharacterOrShip`)** comes only from a mod directory's name ("Amagi(CV) - ..." gives "Amagi(CV)"); split
  mods and loose bundles never get one. The field may be replaced by a reference to a character or ship in the database
  (by id), see the open point in [domain-model.md](domain-model.md), "Character catalog" (user, 2026-10-04). Not now.
- **Tags instead of the skin subtype?** (user, 2026-10-04, an idea): the `live2d` and `dynamic` tags now say the same
  as the subcategory, so they might replace it for skins. That touches Mods (`SkinSubType`), the catalog, the Api and
  the apps' filters, so it is a decision of its own, not part of the importer.
- **Our own export format** ([export-and-import-own-format.md](Backlog/export-and-import-own-format.md)): mods exported
  by the suite will carry a metadata file, `mod-metadata.almm.json` in the mod's root directory (decided 2026-10-16:
  the game files, the preview and all the catalog's metadata). Built 2026-10-20 (step 6, part 4 of
  [desktop-app.md](desktop-app.md)): `MetadataFileRecognizer` runs on every directory before the other recognizers, and
  a directory with the file is the mod it describes (`ModLayout.MetadataFile`), with every other file in it left out
  (`ImportIssueReason.NotInMetadataFile`). It is the one place the planner reads files in full: the listed ones, for
  their hashes. A broken file makes the directory an invalid mod, and what changed since the export asks for the user's
  check; the details are in the backlog item. Tested in `OwnFormatTests`.
- The public shape of the plan is fixed (2026-10-02): `ImportPlanner`, `ImportPlan`, `ProposedMod`, `ProposedFile`,
  `ImportIssue` and the enums `ModLayout`, `ManualReviewReason`, `ImportIssueKind` and `ImportIssueReason`;
  `ImportPlanner` is in `AzurLaneModManager/Shared/AzurLaneModManager.Importing/Planning/`, the rest in `Models/Planning/` (see "Code structure").
  The design's "findings" are `ImportIssue`s in the code.
- ~~What happens to `IModFolderFormat` and the two formats~~: removed 2026-10-06. The test `import` command moved out of
  the Api into `AzurLaneModManager.Api.PrototypingApp` and uses the planner; its `--game-directory` and `--category`
  options stand in for the review of loose backgrounds, which the old `loading-backgrounds` format simply assumed were
  in `loadingbg`.
- The game's own hash manifest ([game-hash-manifest-files.md](Backlog/game-hash-manifest-files.md)) could later confirm
  that a target path exists in the game, and give a loose bundle its game directory. Not now.
- **Reading the bundles themselves** (user, 2026-09-29, later): the files are Unity AssetBundles, which .NET can read,
  for example with AssetsTools.NET, the library behind UABEA (the "Avalonia" edition of UABE, named after its Avalonia
  UI). A bundle names the assets inside it with their paths in the game, so it could tell a loose bundle's game directory,
  which ship and skin it belongs to, and hold images for a preview. That would make decision 3's "ask the user" rare and
  could make dump splitting exact. Not now. First check that the game's bundles can be read at all (Azur Lane may
  compress or protect them), then decide whether the importer reads contents. That would change decision 5, "names and
  sizes only".
  - A case for it (user, 2026-10-02): a loose bundle (scenario 4's `beianpudunii_2`; since 2026-10-04 every loose
    bundle, see decision 3). The planner cannot know its game directory, and so not its category either: it proposes the mod
    with an empty category and `ManualReviewReason.GameDirectoryUnknown`, and the user picks the directory. Reading the bundle
    would give both.
