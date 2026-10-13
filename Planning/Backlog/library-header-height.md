# The mod library's header and filters take too much height

- **Status:** To do (later)
- **Origin:** user, 2026-10-13 ("the header & filters in the mod-library screen are too large", "vertically")
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md), [mod-card-size-setting.md](mod-card-size-setting.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

Above the cards the library page (`ModListPage`) has the navigation bar, the search box, the row with the three filter
buttons (State, Type, Subtype) and the line with the number of mods. Together they are too tall. It shows most with the
phone held sideways: there they take more than half of the screen's height, so barely one row of cards is visible.

## Ideas (not decided)

- Less tall controls and less space between them: a lower search box and lower filter buttons.
- The search box and the three filters in one row when the page is wide (landscape).
- The count of mods next to the filters, not on a line of its own.
- Let the search box, the filters and the count scroll away with the cards, so the whole height is for cards once the
  user scrolls down.
- A lower navigation bar is the platform's own, and the same on every page.
