# Tapping several mods quickly to install or remove them lags

- **Status:** Open: check on a Release build first
- **Origin:** user, 2026-11-15, in the Android app's library on the emulator (Debug build)
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md),
  [../mobile-app.md](../mobile-app.md)

## What

In the Android app's library, a tap on a card installs the mod, or removes it when it is installed.
Tapping several cards quickly, one after the other, lags badly: the cards and the app answer the taps late.

## First

Try the same on a Release build. A Debug build runs without the compiler's optimisations, so its lag says little; the
work only starts when a Release build lags too.

## To work out (if it does)

- Where the time goes: writing the mods' files through Shizuku, the library's list updating every card, or the
  install's progress, for each tap.
- Whether the taps wait for each other (one install after the other) and the UI waits with them, or the UI thread itself
  is busy.
