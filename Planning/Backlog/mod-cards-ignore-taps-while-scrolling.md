# The mod cards ignore taps while the library scrolls

- **Status:** Open (2026-11-17)
- **Origin:** user, 2026-11-17 ("The mod-cards don't react to clicks / taps while scrolling.")
- **Related:** [small-mobile-ui-touches.md](small-mobile-ui-touches.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

In the Android app's mod library, a tap on a mod card does nothing while the list is still scrolling. Seen on MuMu on
2026-11-17, while testing the library's check of the installed mods.

## Things to check

- Whether it is Android's normal behaviour: during a fling, the first tap only stops the list, and only a second tap
  reaches the card. If so, decide whether the card should take the first tap.
- Whether it happens only while the library's check runs, which keeps the processor busy, or also without it.
- Whether the "i" button behaves the same as the rest of the card.
