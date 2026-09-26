# Button on the home screen to open Azur Lane

- **Status:** Idea
- **Origin:** user, 2026-09-25
- **Related:** [shizuku-form-opening-redesign.md](shizuku-form-opening-redesign.md), [main-form-ui-redesign.md](main-form-ui-redesign.md)

## What

A button on the home screen that launches the game (Azur Lane), so the user can apply a mod and start the game from one
place.

## Open points

- The package name depends on the game's server/region version (the app targets the EN version, see
  [mobile-app-ui.md](../mobile-app-ui.md)), so look it up from the installed packages or make it a setting.
- Hide or disable the button when the game is not installed.
- Android 11+ needs a `<queries>` entry in the manifest to see another app's package.
