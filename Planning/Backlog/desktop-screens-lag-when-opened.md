# The desktop app's screens lag when they open

- **Status:** Done 2026-10-21 (step 7.4 of [../desktop-app.md](../desktop-app.md))
- **Origin:** user, 2026-10-20, while testing the export on their PC (a Debug build)
- **Related:** [../desktop-app.md](../desktop-app.md)

## What

The desktop app's screens take a noticeable moment to appear when they are opened. To look at later.

## Found

Timed in the Windows Sandbox, from the click until the screen stopped changing, with temporary timings in the app for
where the time went:

- Only the first open of a screen in a run lags, most of all Import, then the library and a mod's details; Settings and
  Home do not. A Debug build is clearly slower.
- Building the pages is not it: `InitializeComponent` is quick on every page.
- Import: most of its lag was EF Core's first use of the failed uploads' database (building its model, checking the
  database, compiling the read), on the window's thread before the read's first await. The same read is quick after
  that.
- Library: a small part is creating its controls, the rest the cards' layout and pictures.

## Done

- The failed uploads' database, the desktop app's only one, is prepared in the background when the app starts
  (`FailedUploadStore.PrepareAsync`, by `FailedUploadDatabasePreparation`). The Import screen's first open is now as
  quick as every later one.
- What starts with the app is an `IStartupWork` registered in `MauiProgram`, which `App.OnStart` runs in the
  background without knowing what it is (user, 2026-10-21): the database's preparation, and the mod server's search
  that `App` started itself before.
- Left as they are (user, 2026-10-21): the library's first open (building its page in the background at start would
  only move the time), and the details page, which is fast enough.
