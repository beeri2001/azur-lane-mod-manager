# The desktop window opens as the user left it

- **Status:** Done (2026-12-20), tried in the Windows Sandbox and on a PC with three screens; screens with different
  scaling are only covered by tests
- **Origin:** user, 2026-12-20, while testing the update on the real GitHub: after the update the window was back at its
  first size
- **Related:** [../desktop-app.md](../desktop-app.md), [self-update.md](self-update.md)

## What

The window always opened at 1280 by 800, wherever Windows put it. It now opens with the size and position it had last
time, and maximised when it was. The first start stays at 1280 by 800.

## How

- `WindowPlacementService` (desktop app) reads and sets the real window. The logic around it is in a project of its own
  without MAUI, `DesktopApp.Windowing`, so it has tests: `SavedWindowPlacement` keeps the placement in the settings
  (`Setting.WindowPlacement`), and `WindowPlacementFitter` fits it on the screens there are now.
- The placement is saved half a second after the last change, and when the window closes. Only on closing is not
  enough: the app's own update quits the app without closing the window first.
- The screen's scaling is saved with it, so the window looks as large as it was on a screen with another scaling.
- A maximised window also keeps the size and position it returns to, and opens on the screen it was maximised on. A
  minimised window opens as it was before it was minimised.
- A window that does not lie on the screens as a whole (a screen was disconnected, or its resolution lowered) opens on
  the screen that shows most of it, otherwise on the main screen, and smaller when it does not fit. The saved place is
  kept until the user moves the window, so it opens there again once the screen is back.
- This also moves a window back onto the screen that the user left partly off it on purpose.
