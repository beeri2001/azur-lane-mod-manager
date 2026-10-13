# Button on the home screen to open Azur Lane

- **Status:** Done (2026-09-26)
- **Origin:** user, 2026-09-25
- **Related:** [validate-azur-lane-is-installed.md](validate-azur-lane-is-installed.md), [shizuku-form-opening-redesign.md](shizuku-form-opening-redesign.md), [main-form-ui-redesign.md](main-form-ui-redesign.md)

## What

A button on the home screen that launches the game (Azur Lane), so the user can apply a mod and start the game from one
place.

## Done

- **"Open Azur Lane" button** on the home page (`MainPage`), bound to `MainViewModel.OpenGameCommand`. The view model asks an
  `IGameLauncher` (`GameLauncher`, in the mobile app's services), which finds the game's launch intent through Android's
  package manager and starts it in its own task. It never stops the game (see the rule below).
- **Replaced by a chip while the game is not installed:** `MainViewModel.IsGameInstalled` is checked every time the home page
  appears (`AppearingCommand`), so installing or removing the game shows up when the user comes back to the page. While the
  game is missing, a chip ("Azur Lane (EN) is not installed") takes the button's place; the two are never shown together (see
  [validate-azur-lane-is-installed.md](validate-azur-lane-is-installed.md)). Since the home page was rebuilt (2026-10-13)
  the button stays and is disabled, reading "Azur Lane is not installed", while the game is missing.
- **Package name:** `AzurLaneGame.PackageName` in Core (`com.YoStarEN.AzurLane`, the EN/Global client, the only client
  supported); the prototyping constants use it too.
- **Android 11+ package visibility:** the manifest's `<queries>` lists the game's package (without it the package manager
  reports the game as not installed).
- Tested on MuMu: the button shows while the game is installed, tapping it puts Azur Lane in the foreground, and the
  button is gone while the game is disabled and back once it is enabled again.

## Rule: the app never stops the game

The app may open Azur Lane but must never stop it (no force-stop, no kill, no Shizuku command that ends its process, no
clearing its data) (user, 2026-09-26). `IGameLauncher` only has `IsInstalled` and `Launch`, and a search of the code finds no
other way the app could stop the game. Features that change the game's files must not restart or stop it either: if the game
has to be closed first, the user is told to do it. Stopping the game while testing with `adb` is fine.

## Not done

Checking that the game is installed before anything else that needs it, and telling the user when it is not: see
[validate-azur-lane-is-installed.md](validate-azur-lane-is-installed.md).
