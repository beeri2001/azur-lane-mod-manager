# The importer: recognizing mods in any folder

Design for the new importer ([backlog item](Backlog/importer-format-detection.md)). Status: **tests written, implementation
next** (2026-10-02): [the tests](Tasks/importer-tests.md), then [the implementation](Tasks/importer-implementation.md). It replaces choosing one format per folder (`IModFolderFormat`, `import <format> <folder>`) with an
importer that works out by itself what a folder holds.

**Where it runs:** on the user's PC, in the DesktopApp, not in the Api. It lives in the `AzurLaneModManager.Importing`
library (plain .NET, no UI, no Api code). The DesktopApp reads a folder with it, shows the plan for review, and uploads
the accepted mods through the Api's draft endpoints ([import-and-remove-through-the-api.md](Backlog/import-and-remove-through-the-api.md)).
The Api never reads a folder of mods; its only link today is the `import` command (`ModImporter`), a test tool that is
being retired.

Each proposed mod carries the `ModDraftStart` (Core) that will be sent to `POST /mods/drafts`, so the plan, the review
screen and the upload all work on the same object.

**The review screen must validate thoroughly** (user, 2026-09-29): the DesktopApp only lets the user accept a mod when
everything is filled in correctly. Every file needs a known game folder, the name must not be empty or used twice in the
plan or already in the catalog, and the category and subcategory must be valid values. Invalid mods and open review
reasons must be dealt with before uploading. The planner only proposes; the review screen is where it is checked.

## Why

Downloaded mods come in many layouts, and one download often mixes several. A survey of the user's library on
2026-09-29 found these layouts; about 23,000 files, of which 19,700 are bundles (no extension) and 3,500 PNG images:

| Layout | Example from the library | How common |
|---|---|---|
| **A. Mod folder with game folders**: `<mod>/<game folder>/<bundles>`, often a preview image in the mod folder | almost all of `AL Modpack` and `minori`, all of `Download 2026-09-16` | about 95% |
| **B. Variants**: `<mod>/<variant>/<game folder>/...` with variant folders such as `v1`, `V2`, `CNJP`, `a`, `b`; sometimes next to game folders of the mod itself | `Amagi Red Kite Respite V2`, `Massachusetts Party Dress`, `Ibuki Default` (root plus `CNJP`) | about 30 |
| **C. A loose game folder in a mod-pack**, holding bundles of several ships, sometimes with extra words in its name | `live2d/`, `spinepainting -New5/`, `loadingbg (don't know)/` | about 10 |
| **D. A merged dump**: one folder with every game folder, holding many ships mixed together | `everytrhing [live2d] [dynamic]` (1,920 files) | 1 |
| **E. Loose bundles** with no game folder around them | `Small Files/<date>/bg_10`, `beianpudunii_2` at a mod-pack's root | about 7 |
| **F. Mod-packs inside mod-packs**, any depth | `Jan, Feb and Mar 2026/Shipgirls/<53 mods>`, `New folder/<mod>` | several |
| **G. Things that are not part of a mod** | preview-only folders, `Texture2D/*.png` (sprites extracted from a bundle), `.txt` and `.ini` notes, `.rar`/`.7z` archives, `.ys` files, screenshots such as `x-CAB-....png`, empty folders | throughout |
| **H. Misspelled game folders** | `shipyardicom`, `pantingface` (and `Painting`, which only differs in case) | about 5 |

## Decisions (user, 2026-09-29)

1. **Variants become separate mods**, named `<mod> (<variant folder>)`, for example `Massachusetts Party Dress (v1)`.
   Only one can be installed at a time; the existing conflict check on install already enforces that. Grouping them is
   for later ([mod-groups.md](Backlog/mod-groups.md)).
2. **Dumps are split per ship**: bundles are grouped by their base name (see "Bundle names" below), one proposed mod per
   group, marked for review because the names are game codes, not readable names.
3. **Loose bundles**: known name patterns get their game folder (`bg_*`, `login*` go to `loadingbg`, as today);
   any other loose bundle is proposed with its game folder unknown, and the user picks it when reviewing the import.
   A loose bundle's mod is named after the file alone (`bg_10`). Only when two proposals in one plan would get the same
   name, both get their folder's name added: `login (2026-09-19)` and `login (2026-09-24)`. Whether a name is already
   in the catalog is not the importer's concern; the DesktopApp checks it during the review, and the draft endpoint
   refuses it anyway (409).
4. **Misspelled game folders stay invalid**: letter case is ignored (`Painting` is `painting`), anything else that is
   not a known game folder makes that mod invalid; the rest of the mod-pack is still imported (today's rule).
5. The importer only **proposes**: it returns an import plan (the proposed mods plus findings). Uploading is a separate
   step, after the user has reviewed the plan (in the desktop app later). It reads names and sizes, never file contents,
   and never changes anything on disk.

## How it works

1. **One walk** over the chosen folder, or a single chosen file, records every file with what kind it is: bundle (no extension, not
   empty), image (`.png`, `.jpg`, `.jpeg`, `.webp`), note (`.txt`, `.ini`, `.md`), archive (`.rar`, `.7z`, `.zip`), or
   other.
2. **Recognizers** look at a folder and either claim it, turning it into proposed mods and findings, or pass. They are
   tried from the most specific to the most general. A folder no recognizer claims is searched further, so mod-packs inside
   mod-packs (F) need nothing special. The recognizers are internal: only the plan is public, so they can change freely.
   - *Mod folder* (A): the folder's subfolders are game folders (ignoring case), plus possibly variant folders.
   - *Variants* (B): subfolders that each look like a mod folder, with names that are variant names (`v1`, `V2`,
     `v2 pubes`, `CNJP`, `a`, `b`, ...) rather than mod names. Game folders directly in the mod folder are the base
     variant, named after the mod alone.
   - *Loose game folder* (C): a folder whose name starts with a game folder name (`spinepainting -New5`) and holds only
     bundles. Loose game folders side by side in one folder are taken together and split by base name across all of
     them (user, 2026-10-02), so a mod-pack sorted per game folder (`live2d/amagi_cv`, `shipyardicon/amagi_cv`,
     `paintingface/amagi_cv`) gives one mod per skin, even when other mods sit next to those folders. Such a mod's
     source path is the folder that holds the game folders.
   - *Merged dump* (D): a mod folder whose bundles have more than one base name.
   - *Loose bundle* (E): a bundle file that is not inside a game folder.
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

- Mod name: the folder name without trailing `[tags]`; the tags become the mod's tags, lower case.
- Category and subcategory: all files in `loadingbg` make a `loading-screen` mod, or `login-screen` when the name or a
  file starts with `login`; otherwise a skin: `live2d` (tag or `live2d` folder), `dynamic` (tag or `spinepainting`
  folder), else `static`.
- Ship: the part of the mod name before ` - `, when there is one.
- Preview: in the mod (or variant) folder, an image named `p`, `preview` or `*-pic` wins, otherwise the smallest image;
  a variant without an image of its own uses the mod folder's. Other images are ignored (finding: not the preview).
- Known game folders: the allow-list in `TypedBundleFoldersFormat` (`live2d`, `painting`, `paintingface`, `paintings`,
  `shipyardicon`, `spinepainting`, `loadingbg`, `herohrzicon`, `squareicon`, `storyicon`), compared ignoring case.

## Test scenarios

Each scenario is a small folder tree the tests generate in a temporary directory (file contents are a few bytes; images
only need the right extension and a size), and the plan it must give. They are modelled on the real layouts above.

**Single mods**
1. *One game folder*: `Amagi(CV) - Throne of Fallen Petals Mod [live2d]/live2d/tiancheng_cv_2` gives one mod
   `Amagi(CV) - Throne of Fallen Petals Mod`, skin, live2d, tag `live2d`, ship `Amagi(CV)`, target
   `AssetBundles/live2d/tiancheng_cv_2`. The same when the planner is pointed at the mod folder itself instead of its
   parent.
2. *Several bundles and game folders*: `Littorio Office Lady/` with `painting/` (4 bundles), `paintingface/lituoliao_5`,
   `shipyardicon/lituoliao_5`, a preview `lituoliao_5_rw-pic.png` and another image `00426-6355932.png` gives one static
   skin with 6 files; the `-pic` image is the preview, the other image is ignored.
3. *Dynamic without a tag*: a mod with `painting/` and `spinepainting/` gives a dynamic skin.
4. *A loose bundle*: pointed at the file `bg_10`: a loading-screen mod targeting `AssetBundles/loadingbg/bg_10`; `login`
   gives a login-screen mod; `beianpudunii_2` gives a mod with its game folder unknown (marked for review).

**Mod-packs in one layout**
5. *A mod-pack of mod folders*: three mod folders like scenario 1 plus an empty folder: three mods, and a finding for the
   empty folder.
6. *A mod-pack inside a mod-pack*: `Jan 2026/Shipgirls/<two mod folders>` plus `Jan 2026/Read me.txt`: two mods, the readme
   ignored as a note.
7. *Loose backgrounds by date* (the real `Small Files` layout): `Small Files/2026-09-19/bg_10`,
   `Small Files/2026-09-19/login`, `Small Files/2026-09-24/login` (different content) and
   `Small Files/2026-09-27/login_260924`: four mods: `bg_10` (loading screen), `login (2026-09-19)` and
   `login (2026-09-24)` (login screens, both targeting `AssetBundles/loadingbg/login`), and `login_260924` (login screen,
   targeting `AssetBundles/loadingbg/login_260924`).

**Mod-packs mixing layouts**
8. One mod-pack with a mod folder (A), a mod with variants (B), a loose game folder `live2d/` with bundles of two ships (C),
   a loose bundle at the root (E), a nested mod-pack (F), and a readme: every part gives what its own scenario gives, all in
   one plan.

**Variants**
9. `Massachusetts Party Dress/v1/` and `/v2/`, each with `painting/` and its own `-pic.png`, plus a root image: two mods,
   `... (v1)` and `... (v2)`, each with its own preview.
10. `Ibuki Default/` with `painting/`, `shipyardicon/` and a subfolder `CNJP/painting/`: two mods, `Ibuki Default` and
    `Ibuki Default (CNJP)`; the second has no preview of its own and uses the root's.

**Dumps**
11. *Loose game folder with extra words*: `spinepainting -New5/jianye_5` and `jianye_5_res`: one dynamic mod with base
    name `jianye_5`, marked for review; `loadingbg (don't know)/login`: a login-screen mod.
12. *Merged dump*: `everything [live2d] [dynamic]/` with `painting/` holding the parts of two ships (`aerbien_4`,
    `aerbien_4_n`, `aerbien_4_tex`, `shi_2`, `shi_2_rw_tex`), `live2d/shi_2`, and `loadingbg/login_0227`: three mods
    (`aerbien_4`, `shi_2` with its live2d bundle as a live2d skin, and a login screen), all marked as split from a dump.
13. *Base names*: the examples under "Bundle names" split as described (a unit-level check of the name rule).

**Things that are not part of a mod**
14. `Chapayev Default/paintingface/Texture2D/1.png ... 6.png` is ignored as extracted sprites, and the mod still imports;
    a `.txt` inside a game folder is ignored as a note; a screenshot `x-CAB-<hash>.png` inside `shipyardicon` is
    ignored.
15. A `.rar` in a mod folder is reported as an archive that is not read, and the rest of the mod imports.
16. A `.ys` file in `shipyardicon` is reported as not recognized; a mod left without bundles gets a finding instead of
    becoming a mod.
17. A folder with only images (`Navi Sprites/`) gives no mod, and a finding.

**Invalid**
18. `Jean Bart Party Dress/shipyardicom/x` next to a correct `painting/`: the mod is invalid (unknown game folder
    `shipyardicom`), the rest of the mod-pack still imports. `Painting/` (different case) is fine.
19. A game folder holding a subfolder that is not `Texture2D` (`painting/extra/x`): the mod is invalid.

**Plan-wide**
20. Two proposed mod folders with the same name (the same mod in two mod-packs): both are in the plan, each marked for
    review because the name is not unique (the Api refuses a second mod with the same name). Loose bundles never get
    this mark: they get their folder's name added instead (scenario 7).
21. An empty folder gives an empty plan; a folder or file that does not exist throws (`DirectoryNotFoundException` or
    `FileNotFoundException`).
22. Every file of every scenario appears exactly once: in a mod or in a finding.
23. Planning changes nothing on disk (the files, sizes and write times are the same before and after).

**Mod-packs sorted per game folder** (user, 2026-10-02)
24. A folder holding only game folders, `live2d/`, `shipyardicon/` and `paintingface/`: with the bundles of one skin it
    is a mod folder (one mod, named after the folder); with two skins it is a merged dump (one mod per skin, each with
    its bundles from all three game folders).
25. The same three game folders with two skins, next to a regular mod folder: the regular mod, plus one mod per skin
    with its bundles from all three game folders (loose game folders, taken together).

### Settled while writing the tests (user, 2026-10-02)

- **Issue kinds:** `Ignored` for a note, a non-primary preview, an image in a game folder, extracted sprites and an
  empty folder; `NotRecognized` for an archive, a file of an unknown kind and a folder without bundles; `Invalid` for
  an unknown game folder and a folder inside a game folder.
- **An invalid mod** gets one issue on its mod folder, covering all its files. `Detail` is the unknown game folder's
  name (`shipyardicom`), or the path of the folder inside the game folder, relative to the mod folder
  (`painting/extra`).
- **A folder whose only files are not bundles** (only a `.ys` file, only images) gets one `NoBundles` issue on the
  folder, and no issue of its own for each file in it.
- **A shared preview:** a variant without an image of its own uses the mod folder's (scenario 10), so one image can be
  the preview of several mods. It counts as accounted for once.
- **Split mods** (dumps and loose game folders) get no tags from the folder they were split from, so the tags of
  `everything [live2d] [dynamic]` do not make `aerbien_4` a live2d skin. Every split mod is marked as split from a dump,
  also a login screen from `loadingbg (don't know)`.
- **The base variant** (game folders directly in a mod folder that also has variants) has the layout `Variant`.
- **A loose bundle with an unknown game folder** has an empty category and no subcategory; the review screen requires
  the user to pick the game folder and the category (scenario 4).
- **The source path** of a proposed mod is always a folder: for a loose bundle the folder holding it, also when the
  planner is pointed at the file.
- **An empty folder** given to the planner gives no mods and no issues.
- **A path that does not exist:** `DirectoryNotFoundException` when the folder that should hold it does not exist,
  `FileNotFoundException` when that folder exists but holds nothing with that name.

## Open points

- **To look at later (user, 2026-10-02): scenario 9's root image.** When every variant has a preview of its own, the
  image in the mod folder itself is not used. The tests for now expect an `ImportIssue` with
  `ImportIssueReason.NonPrimaryPreview` for it, but whether that is right (or whether it should, for example, be offered
  as an alternative preview) is still open.
- **Our own export format** ([export-and-import-own-format.md](Backlog/export-and-import-own-format.md)): mods exported
  by the suite will carry a metadata file (for example `mod-metadata.azmm.json`). The importer must recognize such a
  folder before any other layout and take the metadata from the file instead of guessing it from names. Not in the
  first tests, since the format is not designed yet.
- The public shape of the plan is fixed (2026-10-02): `ImportPlanner`, `ImportPlan`, `ProposedMod`, `ProposedFile`,
  `ImportIssue` and the enums `ModLayout`, `ManualReviewReason`, `ImportIssueKind` and `ImportIssueReason`, in
  `AzurLaneModManager.Importing/Planning/`. The design's "findings" are `ImportIssue`s in the code.
- What happens to `IModFolderFormat` and the two formats: they are replaced by the planner, but the Api's `import`
  command (`ModImporter`) still uses them until that command is retired. Proposed: the implementation task only adds
  the planner and does not touch the Api. The old formats are removed together with the `import` command, when the
  DesktopApp can import through the draft endpoints.
- The game's own hash manifest ([game-hash-manifest-files.md](Backlog/game-hash-manifest-files.md)) could later confirm
  that a target path exists in the game, and give a loose bundle its game folder. Not now.
- **Reading the bundles themselves** (user, 2026-09-29, later): the files are Unity AssetBundles, which .NET can read,
  for example with AssetsTools.NET, the library behind UABEA (the "Avalonia" edition of UABE, named after its Avalonia
  UI). A bundle names the assets inside it with their paths in the game, so it could tell a loose bundle's game folder,
  which ship and skin it belongs to, and hold images for a preview. That would make decision 3's "ask the user" rare and
  could make dump splitting exact. Not now. First check that the game's bundles can be read at all (Azur Lane may
  compress or protect them), then decide whether the importer reads contents. That would change decision 5, "names and
  sizes only".
  - A case for it (user, 2026-10-02): a loose bundle whose name matches no known pattern (scenario 4's
    `beianpudunii_2`). The planner cannot know its game folder, and so not its category either: it proposes the mod
    with an empty category and `ManualReviewReason.GameFolderUnknown`, and the user picks the folder. Reading the bundle
    would give both.
