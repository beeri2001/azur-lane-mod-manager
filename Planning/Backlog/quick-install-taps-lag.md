# Tapping several mods quickly to install or remove them lags

- **Status:** Done (2026-11-15): fine on a Release build (checked by adb and by the user by hand); nothing to change
- **Origin:** user, 2026-11-15, in the Android app's library on the emulator (Debug build)
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md),
  [../mobile-app.md](../mobile-app.md)

## What

In the Android app's library, a tap on a card installs the mod, or removes it when it is installed.
Tapping several cards quickly, one after the other, lags badly: the cards and the app answer the taps late.

## First

Try the same on a Release build. A Debug build runs without the compiler's optimisations, so its lag says little; the
work only starts when a Release build lags too.

## Checked (2026-11-15, emulator, a small test library)

Several cards tapped by adb in quick succession (faster than by hand), once to install and once to remove, on a Release
and on a Debug build, with the screen read until every card showed its new state.

The Release build showed every card's new state clearly sooner than the Debug build, and its slowest frames were much
shorter; neither build missed a frame's deadline. So the lag seen was the Debug build's: tapped by hand on a Release
build, it is fine (user, 2026-11-15).

Should it come back (a much larger library, a slower phone), a likely cost is this: every change of a mod's install state (at least two per install: installing, then installed)
reloads the whole library (`ModListViewModel.OnModInstallStateChanged` → `LoadAsync`), and `ShowMod` checks each mod's
files on the UI thread; installs of different mods run side by side, so quick taps queue many such reloads.

## To work out (if it does)

- Where the time goes: writing the mods' files through Shizuku, the library's list updating every card, or the
  install's progress, for each tap.
- Whether the taps wait for each other (one install after the other) and the UI waits with them, or the UI thread itself
  is busy.
