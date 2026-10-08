# Take Prototyping out of the mobile app

- **Status:** To do
- **Origin:** [layout-follow-ups.md](layout-follow-ups.md), 2026-10-08 (user: not a layout problem, so its own item)
- **Related:** [mvvm-ui-actions-to-commands.md](mvvm-ui-actions-to-commands.md)

## What

The MobileApp references `AzurLaneModManager.MobileApp.Prototyping`, so the debug code ships in the app, although
`DebugPage` cannot be reached from the app's UI any more (since `32ff646`). `MauiProgram` still registers it all:
`FileScanner`, `FileScanDebugService`, `FileWriteDebugService`, `ModInstallDebugService`,
`ShizukuKillMidReadDebugService`, `ConcurrencyDebugService`, `SampleModSeeder` and `DebugPage`, several of them through
factory methods with hardcoded test paths.

## To decide

- What of Prototyping is still worth keeping (the debug services were the device tests before the xUnit tests and the
  scratchpad scripts existed), and whether the project stays in the solution at all.
- Then: remove the registrations from `MauiProgram` and the project reference from the app.
