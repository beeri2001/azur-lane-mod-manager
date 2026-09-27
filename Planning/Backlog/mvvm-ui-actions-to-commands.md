# Move UI actions from code-behind handlers to view-model commands (MVVM)

- **Status:** Done for the mobile app (2026-09-25); the debug page is left out on purpose
- **Origin:** user, 2026-09-25
- **Related:** [architecture-overview.md](../architecture-overview.md) ("App structure"), [main-form-ui-redesign.md](main-form-ui-redesign.md)

## What

The pages used to react to taps and lifecycle events in code-behind (about 25 `async void` handlers and `_ =` calls). The
rule is: never `async void`, never `_ =`; UI actions are commands on view models (`async` commands that return a Task), and
background work uses `Task.Run` without an await, with failures logged.

## Done

`MainPage`, `ModListPage`, `SettingsPage` and `ShizukuPage` are XAML bindings to `MainViewModel`, `ModListViewModel`,
`SettingsViewModel` and `ShizukuViewModel`. The building blocks are in the new `AzurLaneModManager.Mvvm` project (commands,
`ViewModelBase`, `IErrorReporter`), navigation and dialogs go through `INavigationService` and `IDialogService`, and the
event bus takes handlers that return a Task.

## Left

- `DebugPage` in the Prototyping project (throwaway, builds its UI in C#, still has its `async void` handlers).
- The desktop app is to follow the same structure.
