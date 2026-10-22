# A black line along the desktop window's edges

- **Status:** Done 2026-10-21, kept as it is: it is Windows 10's own window border (step 7.5 of
  [../desktop-app.md](../desktop-app.md))
- **Origin:** user, 2026-10-17, while testing the import
- **Related:** [../desktop-app.md](../desktop-app.md), [desktop-title-bar-back-button.md](desktop-title-bar-back-button.md)

## What

The whole desktop app has a black bar of one pixel along the left, right and bottom edge of its window, on every page.

## Found

- It is not the app's: on the user's PC the app's content reaches the window's edge, and the line (`#191919`) lies just
  outside it. In Windows Sandbox, Notepad in the same place has the same dark line on its left, right and bottom.
- It is Windows 10's one-pixel window border. Its colour follows the Windows setting "Show accent colour on title bars
  and window borders": dark grey without it, which looks almost black next to a light page. The top has none, as MAUI
  draws the title bar itself (WinUI 3's `ExtendsContentIntoTitleBar`); Notepad has a grey line there.
- An app cannot change that border on Windows 10. Windows 11 lets it set the border's colour (`DWMWA_BORDER_COLOR`),
  not tried, as it could not be tested here.

Kept as it is (user, 2026-10-21).
