# Loading screen mods and the game's custom loading screen setting

- **Status:** Done (2026-11-30): with the setting off, the battle loading screen shows a random `loadingbg/bg_N`; with
  it on, the chosen pictures from the gallery (`gallerypic/bg_N`); the importer now counts `gallerypic/bg_*` and their
  thumbnails as loading screens; building the gallery's copy at import is an idea for later
- **Origin:** user, 2026-11-16, passing on a message from another modder
- **Related:** [assetbundles-directory-survey.md](assetbundles-directory-survey.md),
  [mod-type-follows-its-bundles.md](mod-type-follows-its-bundles.md),
  [install-mods-on-the-phone.md](install-mods-on-the-phone.md)

## What

Another modder replaced a loading screen's texture and put it in the game, but it did not appear among the loading
screens to choose from. Once they turned on the game's custom loading screen setting, it worked. By their account, with
that setting on, the game takes the pictures from somewhere else.

So whether a loading screen mod shows may depend on a game setting, and the pictures may come from another place than
`loadingbg/bg_*`, the only place the apps treated as a loading screen until 2026-11-30 (see
[mod-type-follows-its-bundles.md](mod-type-follows-its-bundles.md)).

## To find out

- Which setting it is, and what it changes: where the game takes the loading screens from with it on and with it off
  (directories and file names, for example on MuMu).
- Whether a loading screen mod has to replace other files than `loadingbg/bg_*` to show with the setting on, and whether
  the importer and the mod types should know those files.
- Whether the apps should tell the user about the setting, for example on a loading screen mod's details or in the
  user docs, once it is clear what it does.

## Found so far (2026-11-17, MuMu, EN game)

The web holds nothing reliable about the setting, so this comes from the game's files.

- **`loadingbg`** (31 files) holds `bg_1` to `bg_12` without `bg_6`, the `bg_build_*` screens and the login screens.
  Each `bg_*` bundle holds the picture twice, as 1920x1080 textures: the normal one and one under
  `ResCategories/FanHX`, the toned-down version some regions get. A mod that replaces only the first may not show
  where the game uses the other.
- **`gallerypic`** (156 files) is the gallery: `bg_1` to `bg_23` and `gallerypic1` to `gallerypic55`, each with a
  `_t` thumbnail (456x656, a crop of the picture), under `Assets/ArtResource/Atlas/Gallery/GalleryPic/`. Its `bg_1`
  is the same picture as `loadingbg/bg_1`; its `bg_13` to `bg_23` are loading screens `loadingbg` no longer has.
- So the loading screens a player can choose from are most likely the gallery's (`gallerypic/bg_*` with their
  thumbnails), not the ones in `loadingbg`. That fits the modder's account: a mod that replaces `loadingbg/bg_N`
  is not among the pictures to choose from, and without the setting it is one picture out of many that rotate.
- **`custom_builtin`** is one bundle of about 24 MB; what it holds is not known.
- **Some bundles have no engine version** (`0.0.0`, see [bundle-contents-research.md](bundle-contents-research.md)):
  in `loadingbg` the newer ones (`bg_10`, every `bg_build_*`, the newer login screens), in `gallerypic` `bg_13` to
  `bg_23` with their thumbnails, and `custom_builtin`. Some other bundle tools refuse them as encrypted, but the
  identity reader and the texture reader read them, pictures included.

## Tried in the game (2026-11-30, MuMu, EN game)

Tried with copies of the game's own bundles, each with a coloured band and a word written over the picture, so a
screenshot shows which copy the game uses. The game took the changed bundles without complaint, also the ones written
back with `0.0.0` as their engine version.

- **The setting** is Profile → Style → Load Screens → "Enable custom settings", not in the game's Settings. With it on,
  the player picks up to 12 pictures ("Selected 0/12", Change). Turning it off asks: "If custom loading screens are
  disabled, a random still image will be displayed on loading screens."
- **Where the pictures show:** on the battle loading screen ("NOW LOADING...", with a tip), when a battle starts. Not
  at the login, the start, the dorm or the island: those opened no loading screen picture at all.
- **The pictures to choose from are the gallery's.** On this account the list held eight pictures, `gallerypic/bg_16`
  to `bg_23` (matched by comparing each with the game's pictures), none of which `loadingbg` has. The game's UI for
  the list names "Gallery", "Manga" and "Default" as its filters, so the manga pages (`mangapic`) can be chosen too.
- **With the setting on, the game shows the gallery's copy:** with `gallerypic/bg_17` chosen and changed, the battle
  loading screen showed the changed picture, and the game opened `gallerypic/bg_17` and no other picture file.
- **The list shows the full picture, not the `_t` thumbnail:** the changed `gallerypic/bg_17` showed its band in the
  list too. The `_t` thumbnails are for the gallery itself.

- **With the setting off, the game picks a random picture from `loadingbg`:** in a battle with the setting off, the
  game opened `loadingbg/bg_10` (and no gallery file), and the loading screen showed that picture.

So the two kinds of loading screen mod are separate: a mod that replaces `loadingbg/bg_N` shows only with the setting
off, as one of the pictures the game picks at random; a mod that replaces `gallerypic/bg_N` shows only with the setting
on, and only when the player owns that picture in the gallery and has chosen it. That is the modder's account: their
`loadingbg` mod was not among the pictures to choose from.

Found by watching which files the game opens (`inotifyd` on the bundle directories, as root) during a battle; a META
Showdown battle simulation costs no fuel, but like every battle it needs free dock space.

How the two copies of a picture differ, and the idea of building the gallery's copy at import:
[loading-screen-mods-build-the-gallery-copy.md](loading-screen-mods-build-the-gallery-copy.md).

## Decided (user, 2026-11-30)

- **The gallery's copies are loading screens too:** a file in `gallerypic` whose name starts with `bg_`, its thumbnail
  `bg_*_t` included, is a loading screen (`ModCategoryClassifier`); the gallery's other pictures (`gallerypic12`) are
  no type of mod yet. A thumbnail goes with its picture when a dump is split (`BundleGrouper`), and a mod without a
  preview gets one from the gallery's picture when it has no `loadingbg` one (`BundlePreviewCreator`).
- **Nothing is built or added for them:** a mod holds the files it came with. Building the gallery's copy from a
  `loadingbg` mod at import, and telling the user about the setting, are ideas for later:
  [loading-screen-mods-build-the-gallery-copy.md](loading-screen-mods-build-the-gallery-copy.md).
