# Redesign when the Shizuku form opens

- **Status:** To do
- **Origin:** user, 2026-09-25
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md), [open-azur-lane-button.md](open-azur-lane-button.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

Today the home page opens the Shizuku form at every startup while Shizuku is not ready (`MainViewModel.StartAsync` through
`IShizukuFormLauncher`), on top of the home page. That is in the way when only the library or the sync is needed.
[mobile-app-ui.md](../mobile-app-ui.md) already says Shizuku is required only to apply or remove a mod and to scan the
game's files, and that the form can be dismissed. It also blocked UI test automation on the phone (a test has to close the
form first).

## To decide

When it should open instead: only when an action that needs Shizuku is pressed (install, uninstall, scan), and/or from the
settings screen and a status chip. Keep "nothing is retried automatically".
