# Loading screen mods and the game's custom loading screen setting

- **Status:** Partly researched (2026-11-17): the game keeps a second copy of the loading screens for its gallery
  (`gallerypic`); which copy it shows with the setting on is still to be tried in the game
- **Origin:** user, 2026-11-16, passing on a message from another modder
- **Related:** [assetbundles-directory-survey.md](assetbundles-directory-survey.md),
  [mod-type-follows-its-bundles.md](mod-type-follows-its-bundles.md),
  [install-mods-on-the-phone.md](install-mods-on-the-phone.md)

## What

Another modder replaced a loading screen's texture and put it in the game, but it did not appear among the loading
screens to choose from. Once they turned on the game's custom loading screen setting, it worked. By their account, with
that setting on, the game takes the pictures from somewhere else.

So whether a loading screen mod shows may depend on a game setting, and the pictures may come from another place than
`loadingbg/bg_*`, the only place the apps treat as a loading screen now (see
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

## Still to try in the game

This needs a changed bundle written into the game on MuMu (see [install-mods-on-the-phone.md](install-mods-on-the-phone.md)):

- With the setting off and on: does a changed `loadingbg/bg_N` show, and does a changed `gallerypic/bg_N` show?
- Whether the choice list shows a changed `gallerypic/bg_N_t` thumbnail.

If the gallery's copy is the one shown with the setting on, a loading screen mod would replace `gallerypic/bg_N` (and
perhaps its `_t`) next to `loadingbg/bg_N`, and the importer and the mod types would have to count `gallerypic/bg_*`
as a loading screen.
