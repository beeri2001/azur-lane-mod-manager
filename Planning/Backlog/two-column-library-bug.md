# The library sometimes shows two wide columns on the emulator

- **Status:** Open; captured once with logs on 2026-09-26 (see below), cause found, fix not done
- **Origin:** user, 2026-09-25 (seen several times on MuMu)

## What

On MuMu (2560 px wide, landscape) the mod library sometimes opens with two wide columns instead of six. Opening it again
gives six. The page is meant to fit as many columns as fit at the minimum card width (`MinimumCardWidth`, set in
`ModListPage.OnSizeAllocated`).

## What is known

- Not reproduced in about 25 attempts with logging (at different delays after launch, first runs and normal starts). On
  the normal path the log shows `OnAppearing Width -1`, then `OnSizeAllocated width 1137.8` and a span of 6.
- Only seen on MuMu; the user suspects an emulator quirk.

## Captured on 2026-09-26 (first time with the logging in place)

Seen on MuMu (instance 2, Debug build) while a scripted test opened the library during a sync (a sync was running and the
list was being filled at the same time). The `SPAN` log of that open:

```
16:09:33.571 OnAppearing Width -1 span 2
16:09:34.041 OnSizeAllocated width 1137.78 height 576, span before 2
16:09:34.041 span now 6
```

That is the same sequence as a normal open, and the page did set the span to 6. Yet the screen showed two wide columns, and
Glide's log for the same moment says the cards were laid out `1237x288` (two columns; a six-column card is `391x288`) at
16:09:34.07, right after the span change. So the calculation in `OnSizeAllocated` is right, and the list's native layout kept
its two-column state instead of applying the new span. The cards were already in the list (the sync had filled it) when the
span changed, which is probably what matters: the span change arrives while the list has items and a layout in progress.

Ideas to try (not done): set the span before the items are shown (for example only fill `Items` after the first
`OnSizeAllocated`), or set it again after the layout, or use a real width-based layout that does not depend on the span
property. Reproducing is easier now: open the library while a sync is running and filling the list.

## Testing rule

It is not tested for separately (it was tried and could not be reproduced). Instead, every test that opens the mod library
checks how many columns the page shows (6 on MuMu landscape, 2 on the phone in portrait); when the count is wrong, the
`SPAN` logging is read at once and compared with a normal open.

## How to catch it

Temporary `SPAN` logging is kept in the working tree of `ModListPage.xaml.cs` (never committed). When it recurs, read
`adb logcat -d | grep SPAN` at once: the width the page was given and the span it set. Then find the cause and remove the
logging.
