# The Windows programs hand over to their launcher when an update was cut off

- **Status:** Done (2026-12-31): the handover and the taskbar pin, both tried with a release build in the Windows Sandbox
- **Origin:** user, 2026-12-22, after the mod server on Linux got the same: what happens when the user starts the program
  itself instead of its launcher?
- **Related:** [self-update.md](self-update.md) (the launchers and the swap),
  [release-structure.md](release-structure.md),
  [../Tasks/linux-release-self-update.md](../Tasks/linux-release-self-update.md) (the same for Linux)

## What

A release has its launchers at the top, and the programs they start one directory down
(`DesktopApp\AzurLaneModManager.DesktopApp.exe` and `Api\AzurLaneModManager.Api.Tray.exe`). A user can start those
directly. Almost everything then works the same: the library and the settings are the same ones, an update starts the
launcher itself, and the programs and the entry that starts the mod server with Windows start each other through the
launchers.

One thing does not: only a launcher finishes or undoes a swap that a power cut interrupted. A program started directly in
that state can run without the user's settings, and refuses every update with "Earlier update did not finish. Restart app
and try again.", which does not help a user who keeps starting the same program.

Starting the program directly is not rare: a taskbar pin made from the running app pointed to the program instead of its
launcher (checked with 0.1.5).

## What to build

- **Hand over when a swap is not finished.** At its start, a program that finds a swap journal in its `Update\<program>\`
  starts its launcher with `--wait-for-process=<its own process id>` and its own arguments, and ends. Without a journal,
  a start does not change.
- **Never without end.** When the launcher cannot finish the swap or delete the journal, it starts the program anyway,
  which must not hand over again. The launcher has to tell the program that it started it.
- **A taskbar pin that points to the launcher.** Windows lets a window say what a pin made from it starts
  (`System.AppUserModel.RelaunchCommand`, with the name and icon that go with it). Windows only uses it on a window with
  an application id of its own (`System.AppUserModel.ID`), and the id has to be set after the others.

## Built (2026-12-31)

- `LauncherHandover` (`AzurLaneModManager.Releases`) is the handover for both programs. The tray program asks it right
  after its check that no other one runs, the desktop app in its own `Main` (`Platforms/Windows/Program.cs`), before
  WinUI starts and before anything reads the settings.
- A launcher sets the environment variable `AZURLANEMODMANAGER_STARTED_BY_LAUNCHER` for the program it starts, and that
  program never hands over, as with the start script on Linux. When Windows refuses to start the launcher, the program
  runs as before.
- When even undoing the swap fails, the launcher still shows its message and does not start the program, as before.
- Tried with the real launcher and a small stand-in program: a swap cut off before the settings were carried over, a
  finished one, one being undone, and a journal that cannot be deleted. Each time the program handed over once and then
  ran with the user's settings and its arguments. Without a journal it just ran.
- Tried in the Windows Sandbox with a release build, the desktop app and the tray program each started directly: a swap cut
  off before the settings were carried over, one being undone, and a finished one whose old files could not be deleted. Each
  time one program ran in the end, with the user's settings. Without a journal it just ran.
- `TaskbarPinService` (desktop app) gives the window the launcher as what a pin made from it starts, with the app's name
  and the id `AzurLaneModManager.DesktopApp`. An app built from the source has no launcher, and its window stays as it is.
  The tray program has no window to pin.
- Tried in the Windows Sandbox: a pin made from the running app points to the launcher, the app opens under that same
  button, and starting it from the pin after a cut-off update brings the user's settings back.
- A pin made with 0.1.5 or older still starts the app itself (which hands over when needed), but the app then gets a second
  button beside that pin. Removing the old pin and pinning the running app again solves it.

## Not chosen

- **The launchers as the only executables** (user's idea, 2026-12-22). A launcher that runs the program inside its own
  process would have to take over what the Windows App SDK expects in the app's own executable, and would no longer be
  the small independent program that can replace the rest. An executable renamed so that it cannot be double-clicked
  looks suspicious to virus scanners.

When the power cut left no program to start, only the launcher can help, as today.
