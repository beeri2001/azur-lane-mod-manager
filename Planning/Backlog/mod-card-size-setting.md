# Setting for the mod card size

- **Status:** Done (2026-10-13)
- **Origin:** user's ToDo comment, 2026-09-25
- **Related:** [mobile-app-ui.md](../mobile-app-ui.md), [main-form-ui-redesign.md](main-form-ui-redesign.md)

## What

A setting for how big the mod cards are in the library.

Before, the minimum card width was fixed (`MinimumCardWidth` in `ModListPage`, which decided the number of columns) and
the card height was 200 dp, so the card's shape changed with the screen width.

## Decision (user, 2026-10-08)

- The setting lives in the **settings screen**, not on the library page: Small, Medium or Large, with a small preview and
  how many columns that gives on this device.
- In portrait, Small / Medium / Large are 3 / 2 / 1 columns (Medium is today's 2); in landscape as many as fit.
- The size changes the card's width (and so the number of columns), never its shape: the preview area keeps one fixed
  aspect ratio, 3:4, so a saved preview position looks the same at every size
  ([preview-image-display-settings.md](preview-image-display-settings.md)). **Changed 2026-10-13:** the fixed shape is
  a square, see below.

## Done (2026-10-13)

- **The choice:** `ModCardSize` (Small, Medium, Large), remembered by `ModCardSizeService` in the mobile app
  (`Setting.ModCardSize`, through the settings store since 2026-10-13; Medium until the user chooses).
- **Columns:** each size has a smallest card width and a smallest number of columns: Small 120 dp and 3, Medium 180 dp
  and 2 (what the library did before), Large 360 dp and 1. The library shows as many columns as fit at that width, never
  fewer than the size's number, so a phone held upright shows 3 / 2 / 1 and a wider screen more (MuMu upright: 5 / 3 /
  1).
- **Shape:** the card's preview is a square (1:1) frame at every width (`AspectRatioView` in the shared Ui project, as
  tall as its width makes it; the shape is `ModCard.PreviewHeightPerWidth`, in the shared Ui project since 2026-10-17), with a text area of a fixed
  height under it. The image fills the frame, centred. See "The frame is square, not 3:4" below.
- **Settings:** a "Mod card size" card under the theme, with the three choices, a preview and a line such as
  "2 columns upright · 4 sideways on this phone". The preview is one row of made-up cards, one per upright column, never
  real mods: each is built like a card of the library (user, 2026-10-13), with a placeholder colour and its letter,
  and under it the name ("Mod #1", "Mod #2", ...) and a made-up subtitle in a text area of the same height
  (`ModCardPreview`). The section grows so the row shows the cards whole (user, 2026-10-13; the mockup cut them off at
  a fixed height), which makes it tall for Large. The row is as wide as the settings card, not as the library, so a
  preview card is a little narrower than a real one. The counts are worked out from the whole screen, so
  sideways can be one more than the library shows on a phone whose camera cutout or system buttons take width.
- **Applied on return:** the library reads the choice each time it appears, no restart.
- Checked on MuMu upright, light and dark: the three sizes in the settings and in the library. Not checked: sideways,
  the phone.

## Open

- The card's whole shape differs per size, because the text area is 72 dp at every width: on a phone about 111 × 183
  for Small, 173 × 245 for Medium and 360 × 432 for Large (calculated). Only the preview's frame is one fixed shape,
  which is what the saved preview positions need. Look at it again if a size looks wrong on a device.

## The frame is square, not 3:4 (user, 2026-10-13)

The design said 3:4. Built that way, the card became much more upright than before and the preview took most of it
("the card preview to info ratio changed a bit too much", "the card is a bit too vertical"). The user liked the preview
a bit larger than before, and chose a shape in between the old card and the 3:4 one. On a phone with Medium cards
(173 dp wide; calculated, not measured on the phone):

| Preview frame | Card (width × height, dp) | Preview's share of the height |
|---|---|---|
| Before: a fixed 128 dp, wider than tall | 173 × 200, about 7:8 | 64% |
| **Square (built)** | 173 × 245, about 5:7 | 71% |
| 3:4 (the design) | 173 × 303, about 4:7 | 76% |

The frame stays one fixed shape at every card size and orientation, as the preview position editor needs: a saved
centre point and zoom look the same on every card. The editor's card frame is therefore square too
([preview-image-display-settings.md](preview-image-display-settings.md)).
- The texts on a small card are as big as on the others, so names are cut off sooner; the mockup used smaller text for
  small cards. Decide when the texts are reviewed ([review-all-texts.md](review-all-texts.md)).
