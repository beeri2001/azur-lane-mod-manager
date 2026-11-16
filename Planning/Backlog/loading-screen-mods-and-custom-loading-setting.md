# Loading screen mods and the game's custom loading screen setting

- **Status:** Open (to research)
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
