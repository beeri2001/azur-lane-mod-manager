# A mobile-app wrapper class around Mod

- **Status:** Later; do it when the next piece of per-mod information would become another parameter
- **Origin:** user, 2026-09-26 (about `ModListItem.Update(Mod mod, string? previewPath, bool isFullySynced)`: "if this becomes any more, I want the mobile app to define a wrapper class around Mod which has all of the extra properties the app needs to know")
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md), [keep-scroll-position-on-reload.md](keep-scroll-position-on-reload.md)

## What

The library card is built from a `Mod` plus what only the phone knows about it: where its preview image is, and whether all of
its files are on the phone. Both are passed next to the mod (`Update(mod, previewPath, isFullySynced)`, and the constructor).
The plan is a class in the mobile app that holds the `Mod` and those phone-only facts as properties (the preview path, the
sync state, later whatever else the card or the installer needs), built in one place when the list is loaded, and passed to
`ModListItem` and the installer as one value.

## Trigger

A fourth piece of per-mod information. Until then the parameters stay as they are.

## Notes

- The installer also asks the same questions (is the mod fully on the phone), so the class is not only for the card.
- `ModListItem` already wraps the `Mod` it shows; this would move the phone-only facts out of its parameters.
