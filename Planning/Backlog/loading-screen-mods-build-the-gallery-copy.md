# Loading screen mods also replace the gallery's copy, built at import

- **Status:** Idea (2026-11-30), for later
- **Origin:** user, 2026-11-30, after the loading screen test in the game
- **Related:** [loading-screen-mods-and-custom-loading-setting.md](loading-screen-mods-and-custom-loading-setting.md),
  [mod-type-follows-its-bundles.md](mod-type-follows-its-bundles.md), [../importer.md](../importer.md)

## What

The game shows a loading screen from one of two copies of its pictures
([loading-screen-mods-and-custom-loading-setting.md](loading-screen-mods-and-custom-loading-setting.md)): a random
`loadingbg/bg_N` with its custom loading screen setting off, and the player's chosen `gallerypic/bg_N` with it on. A mod
that replaces only `loadingbg/bg_N` never shows with the setting on.

The idea: when a loading screen mod is imported, the importer also builds the gallery's bundle for the same picture
from the mod's picture, and adds it to the mod. Installing stays a plain copy of the mod's files, so the Android app
needs nothing new.

## How the two copies differ (2026-11-30, MuMu, EN game)

The bundles are never the same file, so the gallery's copy cannot be the mod's file under another name: it has to be a
new bundle.

- **The path inside the bundle**, which the game looks the picture up by: `Assets/ArtResource/Atlas/LoadingBG/bg_N.jpg`
  in `loadingbg`, `Assets/ArtResource/Atlas/Gallery/GalleryPic/bg_N.jpg` in `gallerypic`.
- **The number of pictures:** a `loadingbg` bundle holds two, the normal one and one under `ResCategories/FanHX`; a
  `gallerypic` bundle holds one, and the gallery's thumbnail is a bundle of its own (`bg_N_t`, 456x656, a crop). The
  FanHX copy is mostly the same picture, but for `bg_2` and `bg_5` it is framed a little differently.
- **The engine version** can differ: `loadingbg/bg_10` has none (`0.0.0`), `gallerypic/bg_10` has 2022.3.62f3.
- **The pictures** (`bg_1` to `bg_12`, the game has no `bg_6`): the same, pixel for pixel, for most; the same picture
  compressed again (tiny differences) for `bg_9` and `bg_10`; **two different pictures for `bg_7`**.
- **Only `bg_1` to `bg_12` exist in both.** `gallerypic/bg_13` to `bg_23` have no `loadingbg` copy.

## Points to work out

- **A bundle writer.** The suite only reads bundles today. Building one means encoding the texture (ASTC, format 50, as
  the game's) and writing an LZ4 bundle. Both worked in the test with a Python bundle tool; the suite needs its own, and
  an ASTC encoder is native code that has to run where the mod server runs, Linux included.
- **Pairing by picture, not by number.** `bg_7` shows that the same number can be two pictures. Pair by comparing with
  the game's own pictures, or leave a mod without a clear pair as it is.
- **The thumbnail:** the loading screen list shows the full picture, so `bg_N_t` is only needed for the gallery itself;
  whether to build it too.
- **The mod's files are then partly the suite's work, not the modder's.** The mod's details should say which file was
  built, and a re-import should build it again rather than keep an old one.
- **It only helps** a player who owns that picture in the gallery and turned the setting on.
- **Telling the user about the setting** (Profile → Style → Load Screens), on a loading screen mod's details or in the
  user docs: which copy a mod replaces decides when it shows.
