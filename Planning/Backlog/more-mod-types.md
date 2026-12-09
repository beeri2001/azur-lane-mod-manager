# More mod types, before the first release

- **Status:** Faction loading screens built (2026-12-09), with the screen as their preview; tried through the apps on
  MuMu. The mods on disk hold no other new type (2026-12-09); which other types to support is still open.
- **Origin:** user, 2026-12-08 ("Add more mod-types")
- **Related:** [mod-type-follows-its-bundles.md](mod-type-follows-its-bundles.md),
  [assetbundles-directory-survey.md](assetbundles-directory-survey.md),
  [game-hash-manifest-files.md](game-hash-manifest-files.md),
  [loading-screen-mods-and-custom-loading-setting.md](loading-screen-mods-and-custom-loading-setting.md),
  [first-release-checklist.md](first-release-checklist.md), [../importer.md](../importer.md)

## What

The apps knew four types of mod (`ModConstants.Categories`): skins, character paintings, loading screens and login
screens. A mod whose bundles belong to none of them cannot be imported as what it is. Before the first release, the
apps should know the types that mods shared by modders actually use.

## Faction loading screens (`newloading`)

The one new type found among the mods looked at: a set of 9 bundles in a game directory the suite did not know,
`newloading` (`loading_01` to `loading_10`, there is no `loading_08`).

### How the game uses them (2026-12-09, MuMu, EN game)

- **When:** while the game starts, before the first tap. The screen shows a faction's name and emblem, one of its ships
  and a background; each start picks one of the factions.
- **Where the game keeps them:** in its OBB (`assets/AssetBundles/newloading/loading_NN.ys`, plus a small
  `loading_data`), not among its downloaded bundles, and `hashes.csv` does not list them.
- **A copy in the downloaded bundles wins:** with the mod's bundles in `files/AssetBundles/newloading/`, the game used
  them. With `loading_04` copied under all nine names, every start showed the Royal Navy, five times in a row; with
  the directory removed again, the starts showed other factions. So a bundle holds a faction's whole screen (name,
  ship and background), and the game reads a copy it does not list in `hashes.csv`.
- **What the mod changes:** the ships' pictures on these screens; the backgrounds stay the game's. A bundle's largest
  texture is a plain colour layer (1920x1080), not the ship.

### What was built

- `newloading` is a known game directory (`AzurLaneFileConstants.BundleDirectories.FactionLoadingScreens`).
- A new category, `faction-loading-screen` ("Faction loading screen" in both apps); every file in `newloading` is one
  (`ModCategoryClassifier`), and a mod holds no other type's files.
- **One mod per faction** (user, 2026-12-09): a set is split into one mod per picture (`loading_01`, `loading_04`, ...),
  as a directory of loading screens is, so each gets its own preview. A first try kept the set as one mod; it was
  dropped because one mod can show only one preview.
- **The preview is the screen as the game shows it** (user, 2026-12-09), put together from the bundle's prefab by
  `UnityScreenReader` in Bundles and drawn by `UnityPaintingComposer`:
  - Unity's UI layout on a 1920x1080 screen: anchors, pivots, sizes, positions, and scales that carry on to everything
    under them; a half turn counts as a mirror (about the view's axis on both sides, about X or Y on one), other
    rotations are left out. A trimmed sprite is drawn in its own place within its Image.
  - The prefab holds two layouts: the intro (`A`, the ship in the middle) and the screen as it stays (`B`: name, ship
    and the ship's name box). The single-frame clip `anim_loading_init` hides the intro; it is the only clip applied.
    The timed clips (`anim_loading_inout` and the loops) are left out, so a few pieces keep their starting strength
    (the band across the middle is stronger than in the game).
  - Shown are the enabled Images with a sprite under active GameObjects, their alpha multiplied by the CanvasGroups
    above them. Images drawn only by a shader (noise, moving lines) are left out, and so is an Image whose texture is
    not in the bundle (a sprite atlas, another file), without losing the rest of the screen.
- Installing needs nothing new: the Android app creates the missing `newloading` directory, and uninstalling deletes
  the files, so the game falls back to its OBB copies.

### Tried through the apps (2026-12-09, MuMu)

The set, imported into a test library (then still as one mod), synced to the Android app ("Faction loading screen ·
9 files", also in the library's type filter). A tap installed it: the app created `newloading` and wrote the 9 files unchanged, and
the game's start showed the mod's screens. A second tap uninstalled it; the app leaves the empty `newloading`
directory, which does no harm.

## Open question: which other types

Find out which other kinds of mod exist (for example backgrounds, chibis, UI and icons, voices or music) and which of
them the apps should support before the first release. The directory survey lists what each game directory holds; a
new type needs the directories it touches. Among the mods looked at so far, `newloading` was the only game directory
the suite did not know.

### The mods on disk (2026-12-09)

All mods on disk were looked through, and the archives that could be read: every bundle is in a game directory the
suite already knows.
Nearly all are skins (`painting`, `paintingface`, `shipyardicon`, `spinepainting`, `live2d`, with a few `storyicon`,
`herohrzicon` and `squareicon`), next to loading screens, login screens and the faction loading screens.
One 7z archive could not be read; the directories next to it look like its contents.
The other types have to come from mods shared elsewhere, or from the directory survey.
