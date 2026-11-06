# An icon for the apps and the tray program

- **Status:** Done (2026-10-28)
- **Origin:** 2026-10-16, while building the Windows tray program
- **Related:** [../desktop-app.md](../desktop-app.md)

## What

The tray program showed Windows' standard application icon in the tray, because the suite had no icon of its own as an
`.ico` file. It needed a real one, as did the desktop app's window and taskbar button.

## Decisions

- User, 2026-10-28: "AL" over "MM" in a monospaced font, IBM Plex Mono (Bold), in the accent blue
  (`AppPalette.Accent.Action`) on a white rounded square; the letters are 15% wider than the font draws them, and the two rows are 72% of the icon's
  height. JetBrains Mono came
  first, but its letters looked stretched upright and its M's did not please; Fira Mono, Space Mono, Ubuntu Mono and
  Anonymous Pro were compared too. The letters are outlines in the SVG, not text, so no font is needed to show it (the
  font's SIL Open Font License allows that; its reserved name only concerns changed copies of the font itself).

## Done (2026-10-28)

- `Shared/AzurLaneModManager.Ui/Resources/AppIcon/`: `appicon.svg` (the background) and `appiconfg.svg` (the
  letters), on MAUI's 456 by 456 canvas. Both apps' project files use them as their `MauiIcon`, from which MAUI makes
  every size: the desktop app's window, taskbar and program file, and the phone's adaptive icon (its letters at 0.65
  of their size, `ForegroundScale`, so a round mask does not cut them; the manifest names `@mipmap/appicon`).
- The tray program: `appicon.ico` with 16, 24, 32, 48 and 256 pixels (the PNGs MAUI renders for the desktop app,
  packed into one file), as its program icon and, embedded, its tray icon at Windows' small icon size. MAUI's own
  `.ico` for the desktop app holds 64 pixels only. A changed design means making this file again, from a build with
  the resizer's output deleted first (`obj/.../resizetizer`): MAUI keeps its rendered PNGs when only the SVG's content
  changes.
- Checked: the rendered icons at 16, 32 and 256 pixels, and the phone's layers under a round mask.

## Open

- The tray icon could show the mod server's state (running, or could not start) in its own look instead of only in its
  tooltip.
