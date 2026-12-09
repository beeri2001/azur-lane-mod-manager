# The status bar's icons are dark on the Android app's dark header

- **Status:** Done (2026-12-09): the icons are light over the header, and the details page's preview reaches under the
  status bar again, with icons that suit the preview
- **Origin:** user, 2026-12-09, on their phone, in the light theme
- **Related:** [preview-editor-light-theme.md](preview-editor-light-theme.md)

## What

In the light theme, the clock and the icons in Android's status bar were dark, over the app's dark header.
They were hard to read there.
Seen on the home page, on a phone with Android 16.

The header is dark in both themes, so the status bar's icons should always be light over it.

While looking at this, a second fault showed up on a mod's details page: the preview no longer reached up under the
status bar, and a strip in the page's colour stayed above it, in portrait and in landscape.

## Cause

Both came with the move to MAUI 11.

- MAUI 11 sets the status bar's icons itself, by the app's theme: dark icons in the light theme. That replaced the
  light icons `MainActivity` asked for when the activity was created.
- In MAUI 11, a layout keeps clear of the status bar on its own unless it is told not to. The details page reached under
  the status bar, but every layout in it that touched the top pushed the preview down by the status bar's height.

## Done

- The app's window asks MAUI for light icons (`StatusBarTheme.Dark`), in both themes. `MainActivity` no longer sets them.
- On the details page, the layouts that reach the top say so (`SafeAreaEdges="None"`), so the preview goes up to the
  screen's edge again. The back button and the landscape layout keep clear of the status bar.
- The details page picks its icons by what lies under the status bar, since that is now the preview, whose colours are
  only known once it shows. The page draws that strip into an image and measures how bright it is: dark icons over a
  light top, light ones over a dark top. It measures again when the preview has faded in, when it changes and when the
  phone turns.
- The page starts with light icons, like the library, and does not measure while the preview is still loading, so the
  icons do not switch twice.
- When the page starts to close, the icons turn light at once, since the page slides away over the dark header.
- The preview loader keeps the preview in the app's own memory instead of the graphics memory, so the page can read
  its colours.
