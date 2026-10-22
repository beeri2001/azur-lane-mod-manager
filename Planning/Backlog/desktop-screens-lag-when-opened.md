# The desktop app's screens lag when they open

- **Status:** Done 2026-10-21 (step 7.4 of [../desktop-app.md](../desktop-app.md))
- **Origin:** user, 2026-10-20, while testing the export on their PC (a Debug build)
- **Related:** [../desktop-app.md](../desktop-app.md)

## What

The desktop app's screens take a noticeable moment to appear when they are opened. To look at later.

## Measured

In the Windows Sandbox, from the click until the screen stopped changing (the window grabbed every 31 ms; about
0.13 s is as fast as a screen shows there), with temporary timings in the app for where the time went:

| Screen | Debug, first open | Release, first open | Every open after that |
|---|---|---|---|
| Import | 1.2 s | 0.44 to 0.71 s | 0.13 to 0.18 s |
| Library | 0.66 s | 0.40 to 0.46 s | 0.2 to 0.28 s |
| A mod's details | 0.50 s | 0.25 to 0.28 s | 0.2 s |
| Settings, Home | 0.15 s | 0.13 s | 0.13 s |

- Only the first open of a screen in a run lags, and a Debug build is about one and a half to two times slower.
- Building the pages is not it: `InitializeComponent` takes 1 to 21 ms on every page.
- Import: about 0.3 s of it was EF Core's first use of the failed uploads' database (building its model, checking the
  database, compiling the read), on the window's thread before the read's first await. The same read takes 12 ms
  after that.
- Library: about 0.1 s creating its controls, the rest the cards' layout and pictures.

## Done

- The failed uploads' database, the desktop app's only one, is prepared in the background when the app starts
  (`FailedUploadStore.PrepareAsync`, by `FailedUploadDatabasePreparation`). The Import screen's first open now takes
  0.19 to 0.21 s (Release), as every later one.
- What starts with the app is an `IStartupWork` registered in `MauiProgram`, which `App.OnStart` runs in the
  background without knowing what it is (user, 2026-10-21): the database's preparation, and the mod server's search
  that `App` started itself before.
- Left as they are (user, 2026-10-21): the library's first open (building its page in the background at start would
  only move the time), and the details page, which is fast enough.
