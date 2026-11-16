# Enter values in place instead of in a pop-up

- **Status:** Done (2026-11-16)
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

## Tried in a prototype

Three forms were tried on the desktop settings page (2026-11-16):

- **A: a field always in the row**, with Connect or Save shown once the value differs from the saved one: not chosen.
- **B: the row turns into a field**: chosen. The row shows the value as text, like the other rows but without a chevron.
  Clicking it slides a field open under the title, with Connect or Save and Cancel; Enter takes the value as well.
  The field slides closed once the value is taken or cancelled.
- **C: a compact field on the right of the row**, with the title and description on the left, and a check mark inside
  the field once the value differs: nice, but not chosen.

## Decided

- **Form:** option B. The row shows its title and description, with a downward chevron on the right.
  Clicking or tapping it slides a field open between the title and the description: a height tween from 0, with a fade,
  in about 180 ms. The chevron fades out while the row is open and fades back in when it closes.
- **Buttons:** Connect for the address and Save for the threshold, plus Cancel. They are as high as the field, which is
  smaller than the other buttons (34 on the desktop).
- **Taking the value:** with the button or with Enter. Leaving the field takes nothing.
  A click or tap on an open row does nothing, so it is not closed by accident: only the button or Cancel close it.
  The field slides closed once the value is taken or cancelled.
- **A value that is not valid, or an address that cannot be reached:** a line in the warning colour in the row, under
  the description. The field stays open and keeps what was typed. No pop-up.
- **The description** stays under the field while it is open, so "Connecting to…" and the result show there.
- **`IDialogService.PromptAsync`:** removed once the three rows no longer use it; nothing else does.

## Done

- `InlineValueEntry` (Mvvm) holds a row's state: open or not, the typed text, the warning, and the commands to open,
  take and cancel; the owner reads the current value and takes the typed one, returning a warning when it does not.
- `InlineValueEntryView` (Ui) is the row in both apps, with the tweens in its code-behind. The field and its buttons
  are 34 high on the desktop and 40 on the phone, for a finger.
- The three rows use it. The pop-up's explanations became short texts in the row: "Below [5] GB free · 0 never warns"
  for the threshold, and "Empty to search automatically" in the empty address field.
- `IDialogService.PromptAsync` is removed, with its texts.
