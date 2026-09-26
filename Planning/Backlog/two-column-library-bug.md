# The library sometimes shows two wide columns on the emulator

- **Status:** Open, not reproduced on purpose (waiting for it to recur)
- **Origin:** user, 2026-09-25 (seen several times on MuMu)

## What

On MuMu (2560 px wide, landscape) the mod library sometimes opens with two wide columns instead of six. Opening it again
gives six. The page is meant to fit as many columns as fit at the minimum card width (`MinimumCardWidth`, set in
`ModListPage.OnSizeAllocated`).

## What is known

- Not reproduced in about 25 attempts with logging (at different delays after launch, first runs and normal starts). On
  the normal path the log shows `OnAppearing Width -1`, then `OnSizeAllocated width 1137.8` and a span of 6.
- Only seen on MuMu; the user suspects an emulator quirk.

## How to catch it

Temporary `SPAN` logging is kept in the working tree of `ModListPage.xaml.cs` (never committed). When it recurs, read
`adb logcat -d | grep SPAN` at once: the width the page was given and the span it set. Then find the cause and remove the
logging.
