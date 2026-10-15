# Handle "the game's files cannot be reached" in one place

- **Status:** Done (2026-10-15): one handler for every command opens the Shizuku form; the library's check says
  "Unknown - Shizuku unavailable" on every card instead
- **Origin:** user, 2026-10-13 ("I am not sure about every form checking the exception & opening the Shizuku form")
- **Related:** [shizuku-form-opening-redesign.md](shizuku-form-opening-redesign.md), [exception-messages-shown-in-ui.md](exception-messages-shown-in-ui.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

Since 2026-10-13 the Shizuku form opens when an install or uninstall cannot reach the game's files. At first each view
model that started such an action did this itself: it caught the installer's failure, asked
`ModInstallExceptionExtensions.IsGameFileAccessUnavailable` whether an `AzurLaneFileAccessUnavailableException` was
inside it, and opened the form through `IShizukuFormLauncher`. Every new action that needs Shizuku would have had to
repeat that, and one that forgot would show "Could not install" instead of the form. With the rebuilt mod details page
(also 2026-10-13) it moved into one class, `ModInstallActions`, but still only for installing and uninstalling, and the
failure was still recognised by looking inside the installer's exception.

[mobile-app-ui.md](../mobile-app-ui.md) originally described it as "the app catches that in one place and opens this
form".

## Options looked at (2026-10-13)

1. **Leave it as it is.** Simple, but every further Shizuku action repeats the check.
2. **An event** that one subscriber answers with the form. The view models would still need the check to stay quiet,
   only actions the user pressed may publish it, and a swallowed failure that a subscriber somewhere handles is harder
   to follow than a `catch`.
3. **One central handler where commands handle what a view model did not catch.** Chosen (user, 2026-10-15), with the
   file layer's own exception instead of a new type.

## Built (2026-10-15)

**The failure passes through as itself:** `ModInstaller` no longer wraps `AzurLaneFileAccessUnavailableException` in
`ModInstallFailedException` or `ModUninstallFailedException`. It still does its cleanup and state changes first: a
failed install deletes what it wrote, an uninstall or a replaced mod cut off partway is left as a broken install, and
the mod being installed goes back to its previous state. Any later feature that uses Shizuku throws the same type by
itself. The tests that asserted on the wrapped exception (`InstallTests`, `UninstallTests`) now expect it unwrapped
(user's go, 2026-10-15), and new ones cover the files going away while writing, deleting and replacing.

**One handler for every command:** `ICommandFailureHandler` (`AzurLaneModManager.Mvvm`, `Task<bool>
TryHandleAsync(Exception)`). `AsyncRelayCommand` gives it a failure first and reports to `IErrorReporter` only what it
did not handle; a failure of the handler itself is reported too. `ViewModelBase` passes it to the commands it makes,
so every view model takes it. The mobile app's `GameFileAccessFailureHandler` opens the Shizuku form for
`AzurLaneFileAccessUnavailableException`. Background work and event handlers keep reporting to `IErrorReporter` only,
so they never open the form unasked. `ModInstallActions` dropped its special case, and
`ModInstallExceptionExtensions` is gone.

**The check of the installed mods** (when the library appears) also needs Shizuku (user: "Checking whether a mod is
installed also needs shizuku"). It runs as a command too, but it must not open the form every time the library opens,
so it keeps catching the failure itself:

- `ModInstaller.VerifyInstalledAsync` returns an `InstalledModsCheckResult`: `Checked`, `GameNotInstalled` or
  `GameFilesUnreachable`.
- When the game's files could not be reached, every card shows the new status `ModListStatus.Unknown`, "Unknown -
  Shizuku unavailable" (user, 2026-10-15: no extra line in the library, a status all cards get). The state filter has it
  as an option by itself, and the details page shows it too.
- It clears when a check succeeds: when the library appears again, or at once when Shizuku becomes ready while the app
  runs (`ModListViewModel` listens to `ShizukuService.StateChanged`).
- When Shizuku stops while the app runs, every card says it at once, without a check (user, 2026-10-15: after stopping
  Shizuku with the library open, the cards still said "Not installed").
- A tap on such a card tries the install or uninstall as usual, which fails on Shizuku and opens the form.

**Checked:** the tests (Mvvm: the handler handles, does not handle, fails itself; ModInstall: the check's result, the
exception passing through). On MuMu (Release build) with Shizuku stopped: every card said "Unknown - Shizuku
unavailable" (two lines on a medium card), a tap opened the Shizuku form, closing it left the card as it was, and
starting Shizuku again brought every card back to its real state without reopening anything. Four runs installed
nothing; one earlier run left a mod installed, most likely a stray tap (not seen again).

## Open

- A connection lost partway through an install or uninstall opens the form, with the mod left as a broken install and
  no message about it; the card's "Broken install" says what happened. Left as it is.
