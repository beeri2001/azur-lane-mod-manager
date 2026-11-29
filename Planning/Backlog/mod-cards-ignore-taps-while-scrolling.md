# The mod cards ignore taps while the library scrolls

- **Status:** Decided (2026-11-18): stays as it is
- **Origin:** user, 2026-11-17 ("The mod-cards don't react to clicks / taps while scrolling.")
- **Related:** [small-mobile-ui-touches.md](small-mobile-ui-touches.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

In the Android app's mod library, a tap on a mod card does nothing while the list is still scrolling. Seen on MuMu on
2026-11-17, while testing the library's check of the installed mods.

## What was found (MuMu, 2026-11-18)

- During a fling, the first tap only stops the list and does not reach the card; a second tap does.
- It also happens while the library's check is not running, so the check is not the cause.
- The "i" button was not tried.

## Decided (user, 2026-11-18)

The list keeps this behaviour, as Android's lists normally do.
A tap on a card installs or uninstalls the mod, so a tap meant to stop the list should not do that.
