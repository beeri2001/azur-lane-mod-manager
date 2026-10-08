# Redesign when the Shizuku form opens

- **Status:** Decided (2026-10-08); built with the UI redesign
- **Origin:** user, 2026-09-25
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md), [open-azur-lane-button.md](open-azur-lane-button.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

Today the home page opens the Shizuku form at every startup while Shizuku is not ready (`MainViewModel.StartAsync` through
`IShizukuFormLauncher`), on top of the home page. That is in the way when only the library or the sync is needed.
[mobile-app-ui.md](../mobile-app-ui.md) already says Shizuku is required only to apply or remove a mod and to scan the
game's files, and that the form can be dismissed. It also blocked UI test automation on the phone (a test has to close the
form first).

## Decision (user, 2026-10-08)

The form no longer opens at startup. It opens only when an action that needs Shizuku is pressed (install, uninstall,
scan) while Shizuku is not ready, from the Shizuku status card on the home page, or from the settings screen. Nothing is
retried automatically. See [main-form-ui-redesign.md](main-form-ui-redesign.md).
