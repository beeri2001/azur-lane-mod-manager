# Take Prototyping out of the mobile app

- **Status:** Done (2026-10-13): the project is deleted
- **Origin:** [layout-follow-ups.md](layout-follow-ups.md), 2026-10-08 (user: not a layout problem, so its own item)
- **Related:** [mvvm-ui-actions-to-commands.md](mvvm-ui-actions-to-commands.md), [main-form-ui-redesign.md](main-form-ui-redesign.md)

## What

The MobileApp referenced `AzurLaneModManager.MobileApp.Prototyping`, so the debug code shipped in the app, although
`DebugPage` could not be reached from the app's UI any more (since `32ff646`). `MauiProgram` still registered it all:
`FileScanner`, `FileScanDebugService`, `FileWriteDebugService`, `ModInstallDebugService`,
`ShizukuKillMidReadDebugService`, `ConcurrencyDebugService`, `SampleModSeeder` and `DebugPage`, several of them through
factory methods with hardcoded test paths.

## Done (2026-10-13)

Decided by the user: nothing of it is kept ("we know everything works"), and the whole project goes, not only the
app's reference to it.

- The project `AzurLaneModManager.MobileApp.Prototyping` is deleted and taken out of the solution: `DebugPage`, the
  five debug services, `SampleModSeeder` and the old game file scanner (`FileScanner`, `BundleFileScanner`,
  `BundleInfo`, `BundleType`, `ScanResult`).
- `MauiProgram` no longer registers any of it; the factory methods with the test paths are gone.
- The temporary test job of the UI redesign went with it: the "Test: start a progress job" button on the home page,
  `FakeProgressJobService`, `FakeProgressKind` and the "Test job" title.

What the debug services tested is covered by the automated tests and the device test scripts. The last commit that
has the project is `be8e6f2`, should the scanner be wanted for a scan of the game's files later.
