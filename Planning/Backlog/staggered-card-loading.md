# Staggered loading of the mod cards

- **Status:** Only if needed
- **Origin:** user, 2026-09-25

## What

Opening the library with a large catalog (over a hundred mods) is fine on the emulator: about half a second of skipped frames in a
Debug build, none logged in a Release build (slowest frames about 90 ms), and scrolling is smooth. On the phone (Release)
it was also fine (a couple of janky frames, the slowest around 100 to 200 ms). A weaker phone could struggle more.

## If the library turns out to open with a visible pause

Build the cards that are visible at first at once, and add the rest in small batches afterwards (for example a few per
frame or per short delay), instead of filling the whole list in one go. Keep search and filters working on the full list
while it is filling.

## Measure first

Frame stats (`dumpsys gfxinfo`), and a Release build on the phone.
