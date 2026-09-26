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

## Testing rule

It is not tested for separately (it was tried and could not be reproduced). Instead, every test that opens the mod library
checks how many columns the page shows (6 on MuMu landscape, 2 on the phone in portrait); when the count is wrong, the
`SPAN` logging is read at once and compared with a normal open.

## How to catch it

Temporary `SPAN` logging is kept in the working tree of `ModListPage.xaml.cs` (never committed). When it recurs, read
`adb logcat -d | grep SPAN` at once: the width the page was given and the span it set. Then find the cause and remove the
logging.
