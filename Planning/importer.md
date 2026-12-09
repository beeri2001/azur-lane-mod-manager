# The importer: recognizing mods in any directory

Design for the new importer ([backlog item](Backlog/importer-format-detection.md)). Status: **built: `ImportPlanner`
(2026-10-04); the old formats are gone and the test import command uses the planner (2026-10-06); the DesktopApp's
import screen and review (2026-10-17); every bundle is read for its game path (2026-10-22); a mod without a preview gets
one created from its bundles (2026-10-23)** ([the tests](Tasks/importer-tests.md), [the implementation](Tasks/importer-implementation.md)).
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
everything is filled in correctly. The name must not be empty or used twice in the plan or already in the catalog, and
the category and subcategory must be valid values (since 2026-10-28 they always follow from the files, so there is
nothing left to check). (Every file has its game path from its bundle since 2026-10-22.) Invalid mods and open review
reasons must be dealt with before uploading. The planner only proposes; the review screen is where it is checked.

## Why

Downloaded mods come in many layouts, and one download often mixes several. A survey of a large library
of downloaded mods on 2026-09-29 found these layouts; most of its files are bundles (no extension), most of the rest PNG
images:

| Layout | Example from the library | How common |
|---|---|---|
| **A. Mod directory with game directories**: `<mod>/<game directory>/<bundles>`, often a preview image in the mod directory | almost every mod | about 95% |
| **B. Variants**: `<mod>/<variant>/<game directory>/...` with variant directories such as `v1`, `V2`, `CNJP`, `a`, `b`; sometimes next to game directories of the mod itself | `Amagi Red Kite Respite V2`, `Massachusetts Party Dress`, `Ibuki Default` (root plus `CNJP`) | about 30 |
| **C. A loose game directory in a mod-pack**, holding bundles of several ships, sometimes with extra words in its name | `live2d/`, `spinepainting -New5/`, `loadingbg (don't know)/` | about 10 |
| **D. A merged dump**: one directory with every game directory, holding many ships mixed together | `everytrhing [live2d] [dynamic]` (1,920 files) | 1 |
| **E. Loose bundles** with no game directory around them | `<date>/bg_10`, `beianpudunii_2` at a mod-pack's root | about 7 |
| **F. Mod-packs inside mod-packs**, any depth | `<months>/Shipgirls/<mods>`, `New directory/<mod>` | several |
| **G. Things that are not part of a mod** | preview-only directories, `Texture2D/*.png` (sprites extracted from a bundle), `.txt` and `.ini` notes, `.rar`/`.7z` archives, screenshots such as `x-CAB-....png`, empty directories | throughout |
| **H. Misspelled game directories** | `shipyardicom`, `pantingface` (and `Painting`, which only differs in case) | about 5 |

## Decisions (user, 2026-09-29)

1. **Variants become separate mods**, named `<mod> (<variant directory>)`, for example `Massachusetts Party Dress (v1)`.
   Only one can be installed at a time; the existing conflict check on install already enforces that. Grouping them is
   for later ([mod-groups.md](Backlog/mod-groups.md)).
2. **Dumps are split per ship**: bundles are grouped by the skin they belong to (see "Bundle names" below), one proposed mod per
   group, marked for review because the split and the name are worked out from the bundles' names. The mod is named after
   its ship and skin (user, 2026-11-05), such as `Takao - School Romanza`; a default skin is `Takao - Default` (user,
   2026-11-07), and a retrofit's own name already says the ship (`Takao (Retrofit)`). A skin the ships know no name of keeps its code after its ship (`Takao - gaoxiong_9`),
   and what is no known ship's skin keeps its code (`bg_10`, a character the suite does not know). A known character's
   paintings are its name (`Explorer`), and its outfit the outfit's name after it (`Explorer - Closeness on a Holiday`).
3. **Loose bundles**: a loose bundle goes to the game path its bundle names inside it, which gives its category, like
   any mod's (user, 2026-10-22; see "Reading the bundles" below). Never by name patterns such as `bg_*` or `login*`
   (user, 2026-10-04: a pattern per bundle type does not scale). Until 2026-10-22 the user picked a loose bundle's game
   directory in the review. Since 2026-11-07 the loose bundles side by side in one directory are grouped as a dump's
   are (`BundleGrouper`): the bundles of one skin are one mod, named like a dump's skin and marked for a review (user:
   the bundles say which skin they are, so a game directory chosen itself gives one mod per skin, not one per file). A
   loose bundle alone in its group is a mod named after the file alone (`bg_10`). Only when two proposals in one plan would get the same
   name, both get their directory's name added: `login (2026-09-19)` and `login (2026-09-24)`. Whether a name is already
   in the catalog is not the importer's concern; the DesktopApp checks it during the review, and the draft endpoint
   refuses it anyway (409).
4. **Directory names do not place bundles** (user, 2026-10-29): each bundle names its own game path, so a bundle in a
   misspelled game directory (`shipyardicom`) or in a directory inside a game directory (`painting/extra`) goes where it
   names, noted as named otherwise. Until 2026-10-29 both made the mod invalid. Names still decide what a directory is
   (a mod directory has a directory named like a game directory or a variant).
5. The importer only **proposes**: it returns an import plan (the proposed mods plus findings). Uploading is a separate
   step, after the user has reviewed the plan (in the desktop app). It reads names and sizes, and what each bundle says
   about itself (since 2026-10-22), and a mod in the suite's own format's metadata file and listed files in full (for
   their hashes); it never changes anything on disk.

## How it works

1. **One walk** over the chosen directory, or the chosen files, records every file with what kind it is: bundle (no extension, not
   empty), image (`.png`, `.jpg`, `.jpeg`, `.webp`), note (`.txt`, `.ini`, `.md`), archive (`.rar`, `.7z`, `.zip`), or
   other.
2. **Every bundle is read** (`ScannedBundleReader`, since 2026-10-22) for the game path it names inside it
   ("painting/beierfasite_2"), several at once, one per processor core (since 2026-10-28), with a count of how many
   are read so far for the screen (`ImportPlanningProgress`). A bundle goes to that game path, and its base name (see
   "Bundle names") comes from that name, whatever the file is called and whatever directory it is in. A file of the
   "other" kind is read too, and is a bundle after all when it names a game path (2026-10-29): some mods give their
   bundles an extension, such as the `.ys` files in `shipyardicon`.
3. **Recognizers** look at a directory and either claim it, turning it into proposed mods and findings, or pass. They are
   tried from the most specific to the most general. A directory no recognizer claims is searched further, so mod-packs inside
   mod-packs (F) need nothing special. The recognizers are internal: only the plan is public, so they can change freely.
   - *Mod directory* (A): the directory's subdirectories are game directories (ignoring case), plus possibly variant directories.
   - *Variants* (B): subdirectories that each look like a mod directory, with names that are variant names (`v1`, `V2`,
     `v2 pubes`, `CNJP`, `a`, `b`, ...) rather than mod names. Game directories directly in the mod directory are the base
     variant, named after the mod alone.
   - *Wrapped mod directory* (`WrappedModDirectoryRecognizer`): a directory holding otherwise only images, at least one,
     next to one mod directory of one skin is that mod, named after the outer directory (an inner `mod` directory next
     to the mod's pictures, user, 2026-11-07). Next to several mod directories, all of the same skin, it holds their
     variants, whatever they are named (`pube` next to `v1`, `For Global` next to `For JP`), each named
     "mod (variant)" (user, 2026-11-09). Mod directories of different skins are found as they are.
   - *Loose game directory* (C): a directory whose name starts with a game directory name (`spinepainting -New5`) and holds
     bundles. Its subdirectories follow the rules of a mod directory (user, 2026-10-04): one without bundles gets an
     issue of its own, and the bundles of one with bundles go where they name (until 2026-10-29 it made the loose game
     directory invalid). Loose game directories side by side in one directory are taken together and split per skin ("Bundle names") across all of
     them (user, 2026-10-02), so a mod-pack sorted per game directory (`live2d/amagi_cv`, `shipyardicon/amagi_cv`,
     `paintingface/amagi_cv`) gives one mod per skin, even when other mods sit next to those directories. Such a mod's
     source path is the directory that holds the game directories.
   - *Merged dump* (D): a mod directory whose usable bundles belong to more than one skin ("Bundle names"). A file that is not a usable
     bundle makes no skin of its own, so a stray copy or a broken file never splits a mod.
   - *Loose bundle* (E): a bundle file that is not inside a game directory.
4. **What cannot be a game file is left out** (`InvalidGameFileFilter`): a file without an extension that is not a Unity bundle
   (`NotUnityBundle`), a damaged one or one that names no game path (`DamagedBundle`), one that could not be opened
   (`UnreadableFile`), and the second of two files of a mod that name the same game path (`SameGamePath`: the one
   named for the game path stays, since 2026-10-29, as another version kept under a name of its own, such as `1`, is
   not what the mod installs; of two named alike, the one first by its path), and one whose game path no type of mod claims (`UnsupportedKind`, see "Category and subcategory"
   below). Each gets an issue (`NotRecognized`); its mod is proposed without it, keeps its path
   (`ProposedMod.LeftOutFilePaths`) and waits for the user's approval (`ManualReviewReason.FilesLeftOut`); a mod left
   without files is not proposed (user, 2026-10-22). Then a mod of more than one type becomes one mod per type
   (`MixedTypeModSplitter`, see "Category and subcategory" below), and last the preview of a mod no longer proposed
   gets an issue of its own (`PreviewWithoutMod`, `OrphanPreviewReporter`) unless a proposed mod shares it. The filter
   goes first so every file the split sees has a type (user, 2026-10-28). A file that goes elsewhere than its name or directory says is
   marked (`ProposedFile.IsNamedOtherwise`), and the review notes it.
5. **What a mod's own directory holds besides its game files is kept with it** (`UnusedFileFinder`, user, 2026-10-28):
   every file under the directory of a mod found as a whole directory (a mod directory, a variant, the suite's own
   format) that is not a bundle or preview of a proposed mod, nor the metadata file, nor under another mod's own
   directory, becomes one of the mod's unused files (`ProposedMod.UnusedFilePaths`, paths inside the directory), which
   the draft announces: notes, other images, archives, files that cannot be a game file. A directory where several
   mods were found is no single mod's (the skins of a dump), except a mod directory split by type, whose files the mod
   that keeps the directory's name keeps (user, 2026-10-28); a loose bundle has no directory of its own. An exported
   mod's `unused` directory gives its files back at their paths inside it, as the export wrote them, and those its
   metadata file lists are found as such (`UnusedInMetadataFile`, "Listed in the mod's metadata file as kept but not
   used"); each keeps where it is on disk (`ProposedMod.UnusedFileSourcePaths`, the failed uploads' schema 11). What lies
   outside every mod's own directory (at the top of a mod pack) stays only left out. The findings stay as they are: a
   kept file is still no game file. The review keeps them per mod unless the user leaves them out
   (`ReviewedMod.KeepsUnusedFiles`), and the upload sends them. It lists them in the mod's details, "Included in
   mod directory, kept as additional files but not used" (the name the library's details give them), each with its
   finding's reason, under a tick that leaves them out ("left out" then); its "Left out" row no longer
   lists them, nor a directory whose files a mod keeps.
6. **Every file is accounted for**: it is in a proposed mod, or it has a finding (ignored with a reason, or not
   recognized). Nothing disappears silently.
7. **The plan** lists the proposed mods and the findings. A finding carries a path and a reason as an enum value, never
   display text; the app that shows the plan decides the words (see `CLAUDE.md`).

### Bundle names (for splitting dumps)

The name is the one the bundle gives itself (the last part of its game path), not the file's name (since 2026-10-22).
A bundle's name is `<ship code>[_<skin>]` followed by endings for the parts of one skin. The base name is the name with
these part endings removed from the end, repeatedly: `_n`, `_tex`, `_rw`, `_hx`, `_bj`, `_bj<number>`, `_res`,
`_shophx`, `_asmr`, `-mesh`. Examples: `zengkehaijunshangjiang_2_n_rw_hx_tex`, `zengkehaijunshangjiang_2_hx` and
`zengkehaijunshangjiang_2` all have the base `zengkehaijunshangjiang_2`; `aersasi_bj1_tex` has `aersasi`;
`hemuhao_2_res` has `hemuhao_2`; `aimudeng_5_asmr_res` has `aimudeng_5`, although the game lists `aimudeng_5_asmr` as a
skin of its own, because its files go with that skin (user, 2026-11-05). Endings such as `_h`, `_g`, `_alter`, `_idol`, `_doa`, `_tolove`, `_cv_2` are skins
of their own and stay in the base (`mingshi_h_tex` has the base `mingshi_h`).

Mods hold many more part endings than these (`_wjz`, `_front`, `_ex`, `_middle`, `_pt`, `_rw1`, `_shadow`, ...), so a
dump's skin bundles are grouped by the game's ships when the planner has them (`PaintingGroupFinder` in Mods, used by
`BundleGrouper`; user, 2026-10-28):
- A bundle belongs to the longest painting key of a known skin its base name is or starts with, followed by `_`
  (`weida_2_front_tex` belongs to `weida_2`, `tiancheng_cv_2_wjz` to `tiancheng_cv_2`; `shiyan` does not start with `shi`).
- A number after a ship's own (default) key is a new skin of that ship, one the ships do not know yet (`weida_9_tex` is
  the skin `weida_9` of the ship with `weida`); after a skin's key it is a part (`nengdai_6_1` belongs to `nengdai_6`).
  A part ending may follow that number without a `_` (`dafeng_5f1_tex` belongs to `dafeng_5`).
- A name starting with `npc` is the story version of the skin it names (`npcjianye_5` belongs to `jianye_5`).
- A bundle that no ship has but a known character does (the characters that are not ships, see "The character
  painting" below) belongs to that character, by the same longest key: every painting of the character is one group,
  under its main painting (`tansuozhe21_2` belongs to `tansuozhe1_1`, as the game links them all to the Explorer), and
  each outfit a group of its own, as a ship's skin is (`tansuozhe_2`). The `npc` rule above applies to them too.
- Any other bundle that no ship has is the painting of a character the suite does not know (a character painting), grouped
  without its trailing number (`lingyangzhe1_1` and
  `lingyangzhe1_2` are `lingyangzhe1`), unless exactly one skin in the same dump has a key that starts with the same
  word: then it is that skin's (`mengmeng_pt` next to `mengmeng_tolove`).
- Bundles of other types (`loadingbg`, `gallerypic`) keep their base names; a thumbnail of the gallery goes with its
  picture (`bg_17_t` with `bg_17`). A set of faction loading screens (`newloading`) is split the same way, one mod per
  faction, so each gets its own preview (user, 2026-12-09).
The ship lookup (`ShipOrCharacterFinder`) uses the same rules, so a new skin of a known ship gets that ship.

The game lists some skins twice, such as the Dual-Form skin `suweiaitongmeng_3` and `suweiaitongmeng_4`, and links the two
keys (`ShipSkin.MainPaintingKey`). Two linked keys are one skin (user, 2026-11-05): their bundles are one mod, under the key
the game calls the main one (`suweiaitongmeng_4`, which need not be the first by id), so a directory with both is not split.
A Live2D+ skin such as `ankeleiqi_4` has one painting key, so this does not touch it. Without a link, ships of old data
included, the two keys are two skins; the `_asmr` part ending does not depend on the link.

A stray file does not split a mod directory (user, 2026-11-05). A directory is split only when each of its skins has a
painting texture (a painting's `_tex` layer other than a `_bj` background, or a `live2d`, `spinepainting` or `paintings`
bundle). A plain `_tex` counts even though it can be the background, as its name does not say. When all its bundles
are skins and some have one, the bundles of the skins without one are stray files: the directory stays one mod, which is invalid (`ModReviewProblem.FilesOfOtherSkin`) and cannot be
uploaded. That is a fault of the mod, so it is fixed in its directory, not in the app, and imported again. Only a skin of
painting files alone (a layout file or a background layer, which do not work in the game on their own) is a stray: a
skin with a bundle outside `painting`, such as a painting face or a dock card, works on its own and is split off as a
mod of its own (user, 2026-12-01: modded game files, from Android or copied by hand, hold many skins of which only the
face or the dock card is modded; they all became stray files of one mod). A stray dock card or face of another skin in
a mod directory therefore splits it, and the review shows both mods to check.

### Other rules carried over from today

- Mod name: the directory name without trailing `[tags]`. Those tags are not used (user, 2026-10-03/04): a directory name
  says nothing reliable about the files.
- Category and subcategory, from the bundles only, by the game directory each bundle goes to (not the name of the directory
  it was imported from), by `ModCategoryClassifier` in Mods (user, 2026-10-27): a file in a skin's directories is a
  skin (`live2d` with a live2d bundle, `dynamic` with a spinepainting bundle, else `static`); one in `loadingbg` is a
  `login-screen` when its name starts with `login`, else a `loading-screen`; one in `gallerypic` is a `loading-screen`
  when its name starts with `bg_` (the gallery's copy and its thumbnail, `bg_17` and `bg_17_t`, which the game shows
  with its custom loading screen setting on, user, 2026-11-30), and of no type otherwise; one in `newloading` is a
  `faction-loading-screen` (user, 2026-12-09, [more-mod-types.md](Backlog/more-mod-types.md)). The mod's name decides nothing. A mod holds
  files of one type: files of different types in one mod become one mod per type (`MixedTypeModSplitter`; the skin keeps the
  name and the preview, the others get their type added to the name and wait for the user's approval,
  `ManualReviewReason.SplitFromMixedTypeMod`); a file in any
  other game directory (a background in `bg`, for example) is left out with an issue (`UnsupportedKind`, `NotRecognized`),
  as it is not a type the manager supports yet. A bundle of another skin than its neighbours is split off as a
  skin first (layout D), so this only applies to files of one skin. This holds in every layout, a mod in
  the suite's own format included: its metadata file no longer decides the category and subcategory (user,
  2026-10-28, [mod-type-subcategory-and-tags-overlap.md](Backlog/mod-type-subcategory-and-tags-overlap.md)).
- Tags: none. The importer added `live2d` and `dynamic` from the bundles until 2026-10-28, which only repeated the
  subcategory; since 2026-11-14 mods have no tags at all (user), and the tags a metadata file still lists are left out.
- Ships (since 2026-10-23): for a skin, the ship its bundles' names give (see "Open points", "The ship"); none otherwise.
  Until then the part of the mod name before ` - ` was taken as free text.
- Preview: in the mod (or variant) directory, the largest image file, whatever its name (since 2026-10-13; before
  that an image named `p`, `preview` or `*-pic` won, otherwise the smallest). Many mods come with a small `p.png` next
  to the full-size artwork, and the mod details page wants the full one
  ([import-full-size-preview.md](Backlog/import-full-size-preview.md)). A variant without an image of its own uses
  the mod directory's. Other images are ignored (finding: not the preview). A mod split off a merged dump (layout D)
  gets the largest image named after it, and keeps its other images as unused files (`SplitModImageMatcher`, user,
  2026-11-06, [split-mod-previews-from-image-names.md](Backlog/split-mod-previews-from-image-names.md)): names compared
  on their letters and digits only, ignoring case; of the split mods' names and keys, and the names every skin of the
  game gets as a mod and their painting keys ("Vicksburg Default.png", "u31_2.png"), the longest the image's name
  starts with decides, and only "Default", a number and a `p` may follow it. So a name is compared without the "Default"
  it ends with: the default skin's mod (`Vicksburg - Default`) goes by its ship's name too ("Vicksburg.png"). The image goes to none when that name is a
  skin the dump does not hold or one several split mods share, or when another word follows it: packs name images after
  words of their own ("Spring", "Bunny"), which do not say which skin they show. The images of no split mod stay only
  left out. A mod without any image gets a preview
  created from its bundles, after the plan, in the desktop app's review (`BundlePreviewCreator`, since 2026-10-23): the
  whole plain painting, else the painting the mod's own layout puts together from the layers the mod brings (of its
  layouts the one with the most of its layers in the mod, the plain one on a tie, 2026-12-01), else, for the files the phone sent, the painting a reference layout (the game's own layout
  file, sent with the layers, 2026-12-01) puts together from the layers the mod brings, the others left out (of the
  skin's layouts the one with the most of its layers in the mod, the plain one on a tie), else its largest layer (a `_rw` character layer first, the plain painting's before its `_n` and
`_hx` variants, as the plain `_tex` next to one holds what goes behind the character, user, 2026-12-01; a `_bj`
background only when it brings no other), the dock card or a screen's background
  (from `loadingbg`, else the gallery's copy in `gallerypic`, else a faction loading screen in `newloading`, put together from its prefab as the game shows it by `UnityScreenReader`) ([previews-from-bundles.md](Backlog/previews-from-bundles.md)).
  A layout's shown `face` piece whose picture is not among the mod's files gets the lowest-numbered expression of the
  mod's face bundle (`paintingface/` and the layout's name, else its base name), as a modded face bundle rebuilt under a
  new name is no longer the one the layout names (user, 2026-12-09,
  [faces-in-import-previews.md](Backlog/faces-in-import-previews.md)).
- Known game directories: the allow-list in AzurLaneFiles' `AzurLaneFileConstants.BundleDirectories` (`live2d`, `painting`,
  `paintingface`, `paintings`, `shipyardicon`, `spinepainting`, `loadingbg`, `newloading`, `gallerypic`, `herohrzicon`, `squareicon`,
  `storyicon`), compared ignoring case.

### Code structure (2026-10-04)

`AzurLaneModManager.Importing`, one namespace per directory. The functional directories hold only what does the work;
all models are under `Models/`, in a subdirectory named after the part that uses them (user, 2026-10-04: models mixed
in with the functionality make it hard to read what each part does):

- `Planning/`: `ImportPlanner`, the entry point. An app gets it, and the parts it plans with, from dependency
  injection: `AddImporting()` (in the project's root) registers them; the app registers the ships and characters
  (`ShipAndCharacterService`).
- `Scanning/`: `DirectoryScanner`, the one walk over the disk, and `ScannedBundleReader`, which reads every bundle it
  found (through `UnityBundleIdentityReader` of the Bundles project).
- `Recognizers/`: one class per layout behind `IDirectoryRecognizer`, tried in order on each directory.
- `Readers/`: `ModDirectoryReader`, which the mod-directory recognizers share: it chooses the preview and reports what
  is left over in a mod directory; `SplitModImageMatcher`, which finds the images of a merged dump's split mods.
- `Rules/`: the name rules, as internal static classes behind `ImportPlanner`: `ModNameRules` (name and variant
  names), `ModCategoryRules` (category and subcategory from the bundles; how a skin is animated is
  `SkinAnimationClassifier` in Mods; the desktop app only shows both, they are not chosen there).
  A bundle's base name is `BundleNameParser` in AzurLaneFiles; the type of mod a file belongs to (`ModCategoryClassifier`)
  and a skin's ship (`ShipOrCharacterFinder`) are in Mods, for the desktop app's details page too.
- `Building/`: `ImportPlanBuilder` (collects mods and issues, settles names, sorts), and the three steps after the
  recognizers, in this order: `InvalidGameFileFilter` (leaves out of each mod what cannot be among its game files),
  `MixedTypeModSplitter` (one mod per type) and `OrphanPreviewReporter` (an issue for each preview of a mod no longer
  proposed).
- `Models/Planning/`: the public shape: `ImportPlan`, `ProposedMod`, `ProposedFile`, `ImportIssue` and the enums.
  `ProposedMod.Factory` (internal) creates the proposed mods and their drafts, also the ones split off a dump or loose
  game directories.
- `Models/Scanning/`: `ScannedDirectory`, `ScannedFile` and `FileKind`.
- `Models/Recognizers/`: `DirectoryClaim` (what of one directory is claimed), `ModDirectoryShape` (a directory read as
  a mod directory).
- `Reviewing/` (2026-10-17): `ImportReviewValidator`, the checks of the review screen before anything is uploaded
  (see "The review" below).
- `Previews/` (2026-10-23): `BundlePreviewCreator`, a preview from a mod's bundles for a mod without one; its models
  (`BundlePreview`, `BundlePreviewSource`) in `Models/Previews/`.
- `Models/Reviewing/`: `ReviewedMod` (a proposed mod as the user reviews it: it edits the proposal's own
  `ModDraftStart`, no copy of its fields), `ModReviewProblem` and `ModReviewState`.
- `ImportingConstants`: the importer's own names (file extensions, preview names). The game's names
  and the category values are shared through AzurLaneFiles and Mods: `AzurLaneFileConstants` (with the login screen prefix), `KnownGameDirectories` and `ModConstants`.

The services (the scanner, the recognizers, `ModDirectoryReader`) are instances; `ImportPlanner` creates them and
passes each what it needs. Chosen files go through the same recognizers, as the only files of the directory
that holds them. Several directories and files chosen together (dropped on the import page) give one plan: the items
of one directory are planned as that directory with only them in it, so everything dropped from a directory gives
that directory's plan (user, 2026-11-07); a directory chosen alone in its directory is planned as itself; a path
inside another chosen directory is part of it; and the bundles of all of them are counted as one. The directory the planner is pointed at is planned without the directory-without-bundles
recognizer, so it never gets that issue itself.

## The review (2026-10-17)

The desktop app's review screen works on a `ReviewedMod` per proposed mod. The user edits the proposal's draft (name and
ships or characters, chosen as `ModShipOrCharacterChooser` says; the category and subcategory are only shown since 2026-10-27), leaves a mod out, and ticks a mod split from a dump, or one with files left out, as
checked (user, 2026-10-17: a "Checked" tick, with a way to tick all at once; called "Approved" since 2026-10-20). Until
2026-10-22 the user also picked the game directory of a loose bundle there; its bundle gives it now.

`ImportReviewValidator` names each problem of a mod that is imported (`ModReviewProblem`): no name, a name used twice
among the imported mods or taken on the mod server (by a mod in its library or an unfinished upload, which it refuses
too; surrounding spaces and letter case ignored, so the library never holds two mods told apart only by case), a skin
without exactly one ship, and a mod to check (split from a dump, files left out, or changed
since its export) not checked yet. (From 2026-10-21 to 2026-10-22 the review itself checked each file's first bytes for
being a bundle; the planner reads the bundles now. Until 2026-10-28 it also named a missing or unknown category or
subcategory; both follow from the files now.)
The rules of the metadata itself (the name, a skin's one ship, and how names are compared) are
`ModMetadataValidator` in Mods since 2026-10-18 (`ModMetadataProblem`), so the editing of a mod in the desktop app
checks them the same way; `ImportReviewValidator` adds what only an import has.
From the problems, a mod is ready, to check (only not checked yet), invalid, or left out (`ModReviewState`). Only ready
mods are uploaded; `TrimDraft` leaves the spaces around the name out before a draft is sent. A skin needs exactly one ship
(`ShipMissing`, `MoreThanOneShip`, since 2026-10-23).

## Test scenarios

Each scenario is a small directory tree the tests generate in a temporary directory (file contents are a few bytes; images
only need the right extension and a size), and the plan it must give. They are modelled on the real layouts above.

**Single mods**
1. *One game directory*: `Amagi(CV) - Throne of Fallen Petals Mod [live2d]/live2d/tiancheng_cv_2` gives one mod
   `Amagi(CV) - Throne of Fallen Petals Mod`, skin, live2d, no tags, the ship Amagi(CV), target
   `AssetBundles/live2d/tiancheng_cv_2`. The same when the planner is pointed at the mod directory itself instead of its
   parent.
2. *Several bundles and game directories*: `Littorio Office Lady/` with `painting/` (4 bundles), `paintingface/lituoliao_5`,
   `shipyardicon/lituoliao_5`, an image `lituoliao_5_rw-pic.png` and a smaller image `00426-6355932.png` gives one
   static skin with 6 files; the larger image is the preview, the other image is ignored.
3. *Dynamic without a tag*: a mod with `painting/` and `spinepainting/` gives a dynamic skin.
4. *A loose bundle*: pointed at the file `bg_10`, `login` or `beianpudunii_2`: a mod named after the file, at the game
   path its bundle names (`loadingbg/bg_10`, `loadingbg/login`, `painting/beianpudunii_2`), with the category that
   gives (loading screen, login screen, static skin).
4a. *A mod directory packed with its pictures* (user, 2026-11-07): `Belfast Maid/mod/painting/beierfasite_2` with images
   in `Belfast Maid/` gives one mod `Belfast Maid`, whose preview is the largest image of either directory. It is decided
   by shape, not by the inner directory's name: a directory holding one mod directory of one skin and otherwise only
   images, at least one. Directories of only files without bundles next to it (sprites extracted from the bundles) are
   reported as in a mod directory. A directory with only a mod directory in it (a downloads directory), with other files
   or directories with directories, or around a mod directory with several skins is no such mod, and what it holds is
   found as without it.

**Mod-packs in one layout**
5. *A mod-pack of mod directories*: three mod directories like scenario 1 plus an empty directory: three mods, and a finding for the
   empty directory.
6. *A mod-pack inside a mod-pack*: `Jan 2026/Shipgirls/<two mod directories>` plus `Jan 2026/Read me.txt`: two mods, the readme
   ignored as a note.
7. *Loose backgrounds by date* (the real `Small Files` layout): `Small Files/2026-09-19/bg_10`,
   `Small Files/2026-09-19/login`, `Small Files/2026-09-24/login` (different content) and
   `Small Files/2026-09-27/login_260924`: four mods, `bg_10`, `login (2026-09-19)`, `login (2026-09-24)` and
   `login_260924`, each in `loadingbg` as its bundle names, a loading or login screen.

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
16. A file of an unknown kind (`.dat`) in `shipyardicon` is reported as not recognized; a mod left without bundles gets a
    finding instead of becoming a mod. A `.ys` file that is a bundle is one of the mod's files, at the game path it names
    (2026-10-29: in the real mods, every `.ys` file was a bundle).
17. A directory with only images (`Navi Sprites/`) gives no mod, and a finding.

**Bundles in directories the game does not have** (invalid until 2026-10-29)
18. `Jean Bart Party Dress/shipyardicom/x` next to a correct `painting/`: the bundle goes where it names
    (`shipyardicon/x`), noted as named otherwise; until 2026-10-29 such a mod was invalid (user: its bundles name their
    game paths, so the directory's name does not matter). `Painting/` (different case) is fine. A directory of other
    versions (`old/x` naming `painting/x`) gives way to the bundle in the game directory.
19. A game directory holding a subdirectory with bundles (`painting/extra/x`): its bundles go where they name, noted as
    named otherwise, and a copy there gives way to the bundle in the game directory; the same in a loose game directory
    (`live2d/extra/x`).

**Plan-wide**
20. Two proposed mod directories with the same name (the same mod in two mod-packs): both are in the plan, each marked for
    review because the name is not unique (the Api refuses a second mod with the same name). Loose bundles never get
    this mark: they get their directory's name added instead (scenario 7). A skin whose directory is named after its ship
    alone (`Vicksburg`, twice) gets its skin's name added instead, as a dump's skin is named (`Vicksburg - Default`,
    `Vicksburg - Dazzling Diva of the Raceway`), and is marked for the user's check (user, 2026-11-07). Two mods of the
    same skin (a Live2D and a static version) still share that name, and the user names them apart in the review (user,
    2026-11-07).
21. An empty directory gives an empty plan; a directory or file that does not exist throws (`DirectoryNotFoundException` or
    `FileNotFoundException`).
22. Every file of every scenario appears exactly once: in a mod or in a finding.
23. Planning changes nothing on disk (the files, sizes and write times are the same before and after).

**Mod-packs sorted per game directory** (user, 2026-10-02)
24. A directory holding only game directories, `live2d/`, `shipyardicon/` and `paintingface/`: with the bundles of one skin it
    is a mod directory (one mod, named after the directory); with two skins it is a merged dump (one mod per skin, each with
    its bundles from all three game directories). A directory named `AssetBundles` (any letter case) is a copy of the
    game's own, such as the files from Android the desktop app downloads, and its name names no mod: it is a merged
    dump already with one skin, split and named as any dump (`MergedDumpRecognizer`, user, 2026-11-30). Nothing but
    that name tells a copy with one skin from a mod directory.
25. The same three game directories with two skins, next to a regular mod directory: the regular mod, plus one mod per skin
    with its bundles from all three game directories (loose game directories, taken together).

### Settled while writing the tests (user, 2026-10-02)

- **Issue kinds:** `Ignored` for a note, a non-primary preview, an image in a game directory and an empty directory;
  `NotRecognized` for an archive, a file of an unknown kind and a directory without bundles; `Invalid`, until
  2026-10-29, for an unknown game directory and a directory with bundles inside a game directory (now only for a broken
  metadata file).
- **Directories inside a mod directory are judged by what they hold, never by their name** (user, 2026-10-04): no special case
  for `Texture2D`, which is what one mod-pack's creator chose, not a standard. A directory without bundles, next to the game
  directories or inside one, gets a `NoBundles` issue and the mod still imports. A directory with bundles, next to the
  game directories or inside one, is read like a game directory, its bundles going where they name (user, 2026-10-29;
  until then it made the mod invalid).
- **A directory whose only files are not bundles** (only a file of an unknown kind, only images) gets one `NoBundles` issue on the
  directory, and no issue of its own for each file in it.
- **A shared preview:** a variant without an image of its own uses the mod directory's (scenario 10), so one image can be
  the preview of several mods. It counts as accounted for once.
- **Split mods** (dumps and loose game directories) take their category and subcategory from their own bundles, so
  `everything [live2d] [dynamic]` does not make `aerbien_4` a live2d skin. Every split mod is marked as split from a
  dump, also a login screen from `loadingbg (don't know)`.
- **The base variant** (game directories directly in a mod directory that also has variants) has the layout `Variant`.
- **A loose bundle** goes where its bundle names, and gets its category from that (scenario 4; decision 3, since
  2026-10-22). Before, it had an unknown game directory and the review asked for it.
- **Which game directories are known:** only the ones the importer handles today (the eleven in
  `KnownGameDirectories`), not the game's whole list (user, 2026-10-04). The game has many more, such
  as `loadingbg_hx`, `commonbg`, `paintingsother`, `effect` and `ui` (seen on MuMu, 2026-10-04); some login screens
  also have bundles in `effect/` and `ui/`. Add one once the importer handles it. This list judges directory names
  only: a bundle that names a game path in another directory (`commonbg/x`) goes there, as its bundle says (since
  2026-10-22), and a file there no type claims is left out with an issue (`UnsupportedKind`, since 2026-10-27).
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
- **Only with the ship list** (user, 2026-11-06): the plan depends on the game's ships (which bundles form one skin,
  each mod's name and ship, which painting is no skin), so `ImportPlanner.Plan` throws an `InvalidOperationException`
  while the app's `ShipAndCharacterService` knows no ships. Since 2026-12-06 it also throws while it knows no characters
  (`ShipAndCharacterIndex.HasShipsAndCharacters`): without them, every painting of a character would be a mod of its own.
  A character the list does not know, such as one the game added after the list was published, still waits for a check.
  The desktop import and "Import again" refuse with a message while either list is not there; see
  [import-needs-the-ship-list.md](Backlog/import-needs-the-ship-list.md) and
  [import-checks-character-list.md](Backlog/import-checks-character-list.md).
- **The ship** (2026-10-23): a skin gets the id of its ship from its bundles' names (`ShipOrCharacterFinder`): each bundle
  belongs to a known skin, or a new skin of a known ship, by the rules in "Bundle names" (since 2026-10-28), and the skin
  gets that ship when every bundle that belongs to a ship belongs to the same one. Any other mod gets no ship, and a mod in the suite's own format keeps
  the ships of its metadata file. A skin whose metadata file names none (written by hand, or exported before ships were
  kept by id) gets the ship its bundles name, which the user approves (`ManualReviewReason.ShipFromBundles`, user,
  2026-11-14); the format version stays 1, as no release had the old field. The mod's name is no longer read for a ship. The review then wants exactly one ship for a skin
  (`ModReviewProblem.ShipMissing`, `MoreThanOneShip`) and allows any number for other mods; see
  [determine-ship-from-files.md](Backlog/determine-ship-from-files.md).
- **The character painting** (user, 2026-10-28, as the story painting; renamed 2026-11-15): a skin none of whose
  bundles belongs to a known skin, or to a new skin of a known ship (`ShipOrCharacterFinder.NamesNoKnownSkin`), is a painting
  of a character that is not a ship, so its category becomes `character-painting`. It keeps how it is animated (its
  subcategory) and may have any number of ships or characters.
  When its bundles belong to one known character (since 2026-11-15, `ShipOrCharacterFinder.FindCharacterIds`; the characters
  that are not ships, TB, Navi and the Explorer, with their paintings and outfits, are fetched apart from the ships, see
  [api.md](api.md), "Character catalog"), it gets that character's id among its ships or characters: the ids of the
  characters are no ship's, so the apps name it as they name a ship (`ShipAndCharacterIndex.FindName`), and it needs no
  check. Otherwise it waits for the user's approval (`ManualReviewReason.CharacterPainting`): a skin of a ship newer
  than the ship list looks the same. The category is `character-painting` for a known character too (user's decisions
  and the reasons: [import-characters-that-are-not-ships.md](Backlog/import-characters-that-are-not-ships.md)). Its
  files go where a skin's go (`ModCategoryClassifier.CanHold`), so the details page takes a skin's bundles for it and
  keeps it a character painting, and an exported one is imported as a character painting again, with its ships or
  characters and without a review.
- **Tags instead of the skin subtype?** (user, 2026-10-04, an idea): settled on 2026-10-28 the other way round: the
  subcategory stays, worked out from the files, and the importer no longer adds the `live2d` and `dynamic` tags
  ([mod-type-subcategory-and-tags-overlap.md](Backlog/mod-type-subcategory-and-tags-overlap.md)).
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
  the Api into `AzurLaneModManager.Api.PrototypingApp` and uses the planner. Its `--game-directory` and `--category`
  options, which stood in for the review of loose backgrounds, went on 2026-10-22, when bundles started naming their
  own game paths.
- The game's own hash manifest ([game-hash-manifest-files.md](Backlog/game-hash-manifest-files.md)) could later confirm
  that a target path exists in the game. Not now.
- ~~**Reading the bundles themselves**~~: built 2026-10-22
  ([game-file-from-bundle-contents.md](Backlog/game-file-from-bundle-contents.md)). The planner reads every bundle
  through AssetsTools.NET (step 2 of "How it works"): its game path places it and names its skin, so a loose bundle needs
  no review and dump splitting goes by the bundles' own names. Decision 5 changed with it.
