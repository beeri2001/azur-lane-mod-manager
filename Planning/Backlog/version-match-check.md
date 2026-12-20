# Version match check (apps and Api)

- **Status:** Done (2026-10-21)
- **Origin:** user, 2026-09-25
- **Related:** [update-check.md](update-check.md)

## What

The MobileApp and the DesktopApp must check that they are the same version as the Api they connect to, and stop with a
clear message on a mismatch, because the apps and the Api share models, routes and the storage layout and change
together.

## Decided (user, 2026-10-16)

- When the Api tells an app its version does not match, the app tells the user to update the app they are using.
- There is no way to update an app yet (see [update-check.md](update-check.md)), so for now the message only says so.
- The Api does not have to enforce the match on every call for now.

Decided (user, 2026-10-21): the exact build commit has to match, not a contract version raised by hand: every version
of the apps only talks to an Api of its own version. The app checks when it finds the Api. Nothing updates by itself;
the Api leads the updates ([update-check.md](update-check.md)): it tells the apps that a newer version is available,
and an update would be the app asking the Api to update itself, and updating itself. As the two sides are updated
together, the message on a mismatch does not say which one is older: "Version mismatch" (user, 2026-10-22; "update
the older one" left the user guessing which one that was).

For that, the routes an update needs (the identity `GET /`, `GET /version`, and the update check's routes) must stay
the same in every version, and stay usable while the versions differ; the update check makes them that contract.

## Done

- **The build commit:** the .NET SDK writes the commit a build was made from after the "+" of each assembly's
  informational version (`1.0.0+7e522c1…`). `AppBuild` (in `ApiContract`, a registered service) reads it from there;
  a build made outside a git repository has none. A build with uncommitted changes has the commit it was made on.
- **The Api:** `GET /version` (`GetVersionRequest`) answers an `ApiVersion` with its `AppBuild.Commit`.
- **The apps:** `ApiBuildChecker` (in `ApiSearch`) asks an Api that was found which build it is. The same commit, or
  either side not knowing its commit, is the same build; another commit, or an Api without the route (from before the
  check), is another build; no answer is no Api. `DesktopApiDiscovery` and `MobileApiDiscovery` check before they report
  an Api as found. An Api of another build is passed over and the search goes on, so an old Api on another device, or
  an old tray program still running, does not keep the app from its own; the desktop app does not start the shipped
  Api while any other answers, on this PC or on the network (since 2026-12-09; before, only one on this PC, which holds
  the port). Only when no Api of the app's own build answered does the
  search end as `ApiDiscoveryState.OtherVersion` (the phone once it asked every address, since 2026-11-11, instead of when its search gives up after 20 seconds), with no Api to
  use, so nothing (the library, the sync, an upload) uses it. A typed address of another build is the user's choice:
  it is remembered, and ends as the other version at once.
- **What the user sees:** the mod server's card is red and says "Version mismatch" with "App and mod server differ"
  (a tap or click opens the settings scrolled to the Updates row, since 2026-11-17; it searched again before), the desktop library says so in place of "not connected", the
  phone's settings say "Version mismatch: app and mod server differ", and a sync the phone tries meanwhile fails with
  "App and mod server versions differ". Checked on MuMu (2026-10-22) against a mod server of the commit before.
- **Compared again while the app runs** (2026-12-20): the build was only compared when the app found the Api, so an app
  kept using one that was updated meanwhile. `ApiBuildRecheck` now compares it again at the moments listed in
  [update-check.md](update-check.md): a found Api of another build becomes the other version
  (`ApiSearchState.TryReportOtherBuild`), and one that became the app's own build is used again. An
  open import review does not upload to an Api that became another build.

During development, the phone app and the Api must be built from the same commit, or the phone does not use that Api.
