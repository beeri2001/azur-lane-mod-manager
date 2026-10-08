# Setting for the mod card size

- **Status:** Designed (2026-10-08); built with the UI redesign
- **Origin:** user's ToDo comment, 2026-09-25
- **Related:** [mobile-app-ui.md](../mobile-app-ui.md), [main-form-ui-redesign.md](main-form-ui-redesign.md)

## What

A setting for how big the mod cards are in the library.

Today the minimum card width is fixed (`MinimumCardWidth` in `ModListPage`, which decides the number of columns) and the
card height is 200 dp, so the card's shape changes with the screen width.

## Decision (user, 2026-10-08)

- The setting lives in the **settings screen**, not on the library page: Small, Medium or Large, with a small preview and
  how many columns that gives on this device.
- In portrait, Small / Medium / Large are 3 / 2 / 1 columns (Medium is today's 2); in landscape as many as fit.
- The size changes the card's width (and so the number of columns), never its shape: the preview area keeps one fixed
  aspect ratio, 3:4, so a saved preview position looks the same at every size
  ([preview-image-display-settings.md](preview-image-display-settings.md)).
