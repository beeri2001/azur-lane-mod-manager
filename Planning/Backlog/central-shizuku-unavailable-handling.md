# Handle "the game's files cannot be reached" in one place

- **Status:** To think about (no decision yet)
- **Origin:** user, 2026-10-13 ("I am not sure about every form checking the exception & opening the Shizuku form")
- **Related:** [shizuku-form-opening-redesign.md](shizuku-form-opening-redesign.md), [exception-messages-shown-in-ui.md](exception-messages-shown-in-ui.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

Since 2026-10-13 the Shizuku form opens when an install or uninstall cannot reach the game's files. Each view model that
starts such an action does this itself: `ModListViewModel` and `ModDetailsViewModel` catch the installer's failure, ask
`ModInstallExceptionExtensions.IsGameFileAccessUnavailable` whether an `AzurLaneFileAccessUnavailableException` is
inside it, and open the form through `IShizukuFormLauncher`. That works for two view models, but every new action that
needs Shizuku (a scan of the game's files, for example) has to repeat it, and one that forgets shows "Could not install"
instead of the form.

[mobile-app-ui.md](../mobile-app-ui.md) originally described it as "the app catches that in one place and opens this
form". This item is about whether to build that, and how.

## Changed since (2026-10-13)

With the rebuilt mod details page, installing and uninstalling from a card and from the details page go through one
class, `ModInstallActions`, and it is the only place that checks for this failure and opens the Shizuku form. The two
view models no longer do. What is left of this item: an action that needs Shizuku and does not go through
`ModInstallActions` (a scan of the game's files, when it exists) still has to do it itself, and the failure is still
recognised by looking inside the installer's exception.

## Options looked at (2026-10-13, not decided)

1. **Leave it as it is.** Two call sites, both in view models that already handle the installer's failures. Simple and
   easy to follow; the repeating only starts to cost with more actions.
2. **An event.** The installer (or the file layer) publishes "the game's files cannot be reached" on the event bus and
   one subscriber opens the form. What speaks against it:
   - The failure still arrives as `ModInstallFailedException`, which the view models catch to show "Could not install",
     so each of them still needs the check to stay silent. Only the call that opens the form would move.
   - The check of the installed mods (`ModInstaller.VerifyInstalledAsync`) hits the same failure and must stay quiet, so
     only the actions the user pressed may publish the event, and the publisher has to know that difference.
   - A view model that swallows the failure and trusts a subscriber somewhere to open the form is harder to follow than
     a `catch`.
3. **Its own exception type and one central handler** (the option preferred so far):
   - `ModInstaller` throws its own type, for example `RequiresGameFileAccessException`, next to
     `RequiresAzurLaneInstalledException` and `RequiresAzurLaneClosedException`, where it now wraps the failure in the
     general "failed" exception.
   - The view models do not name that type in their `catch`, so it passes through.
   - One rule where commands already handle what a view model did not catch (`ViewModelBase`, which takes an
     `IErrorReporter`) opens the Shizuku form for it. The quiet check keeps catching the failure itself, so it never
     gets there.

## Open points

- How `ViewModelBase` and the error reporter treat an exception a command did not catch has not been read yet; option 3
  depends on it.
- Option 3 changes what the installer throws. The tests that assert on the inner exception (`InstallTests`,
  `UninstallTests`) would change with it: ask the user before touching them.
- A connection lost partway through an install or uninstall opens the form today too, with the mod left as, for
  example, a broken install and no message about it. Decide whether that case should also say what happened to the mod.
