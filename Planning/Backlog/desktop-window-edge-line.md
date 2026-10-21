# A black line along the desktop window's edges

- **Status:** To do
- **Origin:** user, 2026-10-17, while testing the import
- **Related:** [../desktop-app.md](../desktop-app.md), [desktop-title-bar-back-button.md](desktop-title-bar-back-button.md)

## What

The whole desktop app has a black bar of one pixel along the left, right and bottom edge of its window, on every page.

To do before the desktop app is called complete (user, 2026-10-21): step 7.5 of [../desktop-app.md](../desktop-app.md).

## Open

- Find where it comes from: the window's own frame, or a MAUI or WinUI layer that does not reach the window's edge
  (seen on the user's PC; whether Windows Sandbox shows it too is not checked).
