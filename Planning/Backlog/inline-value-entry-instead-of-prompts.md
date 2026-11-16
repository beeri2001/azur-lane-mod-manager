# Enter values in place instead of in a pop-up

- **Status:** Open
- **Origin:** user, 2026-11-16: a row the user clicks, with an arrow, that opens a pop-up to enter a value in is bad UX
- **Related:** [../desktop-app.md](../desktop-app.md), [configurable-disk-almost-full-thresholds.md](configurable-disk-almost-full-thresholds.md)

## What

Rework every row that opens a pop-up (`IDialogService.PromptAsync`, MAUI's `DisplayPromptAsync`) to enter one value,
so the value is entered where it is shown.

## Now

- Desktop app, library maintenance, "Warn when disk is almost full": the row opens a pop-up for the number of GB
  (`LibraryMaintenanceViewModel.ChangeDiskAlmostFullAsync`); a value that is not valid shows a second pop-up.
- Desktop app, settings, the mod server's address: the row opens a pop-up for the address
  (`SettingsViewModel.EnterServerAddressAsync`); saving it connects to that address, and an empty one searches again.
- Android app, settings, the mod server's address: the same (`SettingsViewModel.EnterServerAddressAsync`).

## To decide

- What replaces the pop-up: an entry field in the row itself, or a row that turns into one when clicked or tapped.
- When the value is taken: on Enter or leaving the field, or with a button next to it (the address connects, so taking
  it by accident is not harmless).
- How a value that is not valid is shown: in the row, not in a pop-up.
- Whether `IDialogService.PromptAsync` can then be removed.
