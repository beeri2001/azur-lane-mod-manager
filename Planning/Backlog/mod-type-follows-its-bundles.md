# A mod's type follows its bundles

- **Status:** Done (2026-10-27)
- **Origin:** user, 2026-10-27, after the ship picker was built
- **Related:** [determine-ship-from-files.md](determine-ship-from-files.md), [mod-groups.md](mod-groups.md),
  [assetbundles-directory-survey.md](assetbundles-directory-survey.md), [../importer.md](../importer.md),
  [../desktop-app.md](../desktop-app.md)

## What

A mod's type (skin, loading screen, login screen) and a skin's subcategory can be chosen freely in the import review and
on the details page, while the importer already works them out from the bundles. That left three loose ends:

- **Changing the type on the details page.** Switching a mod to a skin there leaves it without a ship, or with the first
  ship it had: the ship is not found from its bundles there, as the importer does (`SkinShipFinder`).
- **Bundles of more than one type in one mod.** The importer makes a loading or login screen only when every file goes
  to the loading backgrounds directory; anything else is a skin. A mod with a skin's bundles and a loading screen's
  bundle is one skin, which installs both, and nothing points it out. A bundle the suite has no type for (a background
  in `bg`, for example) makes a "skin" without a ship.
- **Whether the type can be chosen at all.** A type chosen against the bundles gives a mod that contradicts its files.

## Decisions (user, 2026-10-27)

- **The type follows from the files, and is never chosen.** Every mod has at least one file, so its type and a skin's
  animation can always be worked out from them. The import review and the details page still show both, but only as a
  label: the pickers go. A wrong type means wrong files, which are fixed by changing the files.
- **Login or loading screen follows from the file names too:** the game's login screens are all `loadingbg/login*`
  (`login`, `login_260924`), its loading screens `loadingbg/bg_*` (and `gallerypic/bg_*` since 2026-11-30, see the
  table); any other file there counts as a loading screen. The
  mod's name no longer decides it.
- **One mod, one type.** A mod only holds files of its own type; there is no mixed or "collection" type, now or later.
  Mods that belong together are combined in groups ([mod-groups.md](mod-groups.md)).
- **The importer splits.** Its point is to turn whatever is imported, a mod pack included, into mods: files of
  different types found together become separate proposed mods, one per type, rather than a refusal.
- **The details page refuses** a file of another type than the mod's, with a problem as for an unusable file.
- **A file no type claims** (a background in `bg` today) gets a problem saying the manager does not support that kind of
  mod yet; it no longer becomes a skin.
- **The details page finds a skin's ship** from its bundles when the files change and it has none, as the importer does:
  `SkinShipFinder` moves to shared code.
- **More types later**, each after checking on MuMu that the game accepts replaced files in its directories.

## The game directories per type

As far as is known (the user agrees, without having checked each one); the skin directories are those named by the
skin's key ([assetbundles-directory-survey.md](assetbundles-directory-survey.md)).

| Type | Game directories |
|---|---|
| Skin | `painting`, `paintings`, `paintingface`, `live2d`, `spinepainting`, `char`, `shipmodels`, `shipyardicon`, `herohrzicon`, `squareicon`, `qicon`, `storyicon` |
| Loading screen | `loadingbg`, files `bg_*` (including `bg_build_*`), and any other file there but a login screen's; `gallerypic`, files `bg_*` with their thumbnails `bg_*_t` (the gallery's copy, which the game shows with its custom loading screen setting on, 2026-11-30) |
| Login screen | `loadingbg`, files `login*` |
| Possible later | backgrounds (`bg`, `commonbg`), voices (`cue/cv-*`), music (`cue/bgm-*`), the gallery's other pictures (`gallerypic/gallerypic*`) |

**Not every game file is a Unity bundle** (checked on MuMu, 2026-10-27, by each file's first bytes): every directory
holds only Unity bundles except `cue` (CRI audio: 4,995 ACB containers, about 50 other files), `originsource` (CRI
`.cpk` videos), `hybridclr` (script DLLs), `sharecfgdata` (the game's data tables), `splitpack` and `painting_filte`
(text lists), and the shadow maps in `dorm3d` and `island`. So voices and music cannot be recognized the way bundles
are: their game path has to come from the file name, not from inside the file.

## Steps

1. **Shared rules** (done): `ModCategoryClassifier` in Mods gives a file's type from its game directory and name, or
   none; `SkinShipFinder` moved to Mods and `BundleNameParser` (a bundle's base name) to AzurLaneFiles.
2. **Importer** (done): classifies with the shared rules (`BundlePlacer`), splits files of different types into
   separate proposed mods (`ManualReviewReason.SplitByType`; files with different base names were already split into
   skins first), and gives a file no type claims an issue (`ImportIssueReason.UnsupportedKind`). The review shows
   both; the type pickers are step 3.
3. **Desktop** (done): the type and animation are chips that only show in the review and on the details page; the details page
   refuses an added file of another type or of none (`EditedModFileProblem.OtherKind` and `UnsupportedKind`, listed
   like an unusable file) and gives a skin without a ship the one its added files name (`EditedModDetails.FindShips`).
   Adding files also gives back a skin's ship that was cleared by hand (the search the user typed is cleared with it).
   `ModShipChooser.KeepFor` and `ShipPicker.ChangeCategory` went with the pickers. What is left of the type, subcategory
   and tags: [mod-type-subcategory-and-tags-overlap.md](mod-type-subcategory-and-tags-overlap.md). Checked in the Windows Sandbox: the
   details page shows both as chips.
4. **Docs** (done): [../importer.md](../importer.md), [../desktop-app.md](../desktop-app.md).
