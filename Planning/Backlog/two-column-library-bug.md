# The library sometimes shows two wide columns on the emulator

- **Status:** Fixed (2026-09-26): the span is right from the start, see "The fix"
- **Origin:** user, 2026-09-25 (seen several times on MuMu)

## What

On MuMu (2560 px wide, landscape) the mod library sometimes opened with two wide columns instead of six. Opening it again
gave six. The page is meant to fit as many columns as fit at the minimum card width (`MinimumCardWidth`).

## How it was caught (2026-09-26)

Not reproduced in about 25 attempts with logging. It then appeared on MuMu (instance 2, Debug build) while a scripted test
opened the library during a sync, when the list was being filled at the same time. The temporary logging showed:

```
16:09:33.571 OnAppearing Width -1 span 2
16:09:34.041 OnSizeAllocated width 1137.78 height 576, span before 2
16:09:34.041 span now 6
```

The same sequence as a normal open, and the page did set the span to 6, yet the screen showed two wide columns. Glide's log
for the same moment said the cards were laid out `1237x288` (two columns; a six-column card is `391x288`) right after the
span change. So the width and the span the page computed were right, and the list kept its two-column layout.

## Why it happens (checked in MAUI's own code)

- MAUI's Android list (`MauiRecyclerView`) creates its native `GridLayoutManager` once, when the list is attached, with the
  span the layout has at that moment (the XAML said `Span="2"`).
- When `GridItemsLayout.Span` changes later, MAUI applies it **at once and synchronously** (`gridLayoutManager.SpanCount = ...`),
  with no check and no deferral. It is a known, timing-dependent weak spot: MAUI issues #8387 and #23266 report span changes at
  runtime not taking effect, and for Android "with a short delay before the change it works".
- The page changed the span from `OnSizeAllocated`, which runs inside MAUI's layout pass. Normally that comes about 100 ms after
  `OnAppearing`, before any cards exist, and works. When the phone was busy (a sync running and filling the list) it came about
  470 ms later, after the cards were already laid out in two columns, and the change was missed.
- A span change made 700 ms after the cards (outside the layout pass) always took effect (8 of 8 cold opens ended with six
  columns, after showing two for a moment), so the problem is the moment of the change, not the span value.

## The fix: the right order, not a timing trick

- The page sets the span in its constructor, from the screen's width (`DeviceDisplay.MainDisplayInfo` in dp), before the list is
  attached. The list is created with the right span and no later change is needed: `OnAppearing` already sees `span 6` (2 on
  the phone in portrait), and `OnSizeAllocated` finds nothing to change.
- If the page's width ever differs from the screen's (the phone is rotated, the window is resized), `OnSizeAllocated` posts the
  change with `Dispatcher.Dispatch`, which runs after the current layout pass, not inside it.

## Checked

- MuMu (instance 2): 15 cold opens of the library gave six columns every time, with `span 6` at `OnAppearing` and no span
  change posted.
- Real phone (Samsung SM-A566B, 384 dp wide in portrait): 4 cold opens gave two columns, and rotating the phone by hand with
  the library open, twice, gave four columns in landscape (832 dp) and two again in portrait; the log showed the change posted
  after each size change, in both directions.
- MuMu cannot test the posted-change path: it does not pass rotation, display-size or density changes on to the app, and
  forcing the phone's rotation through the settings over adb does not work either (the phone ignores it); the phone has to be
  turned by hand.

## Testing rule

It is not tested for separately. Every test that opens the mod library checks how many columns the page shows (6 on MuMu
landscape, 2 on the phone in portrait); a wrong count means the bug is back. The temporary `SPAN` logging that caught it was
removed with the fix; if it recurs, add logging of the width the page is given and the span it has (in `OnAppearing` and
`OnSizeAllocated`) and read it with `adb logcat` at once.
