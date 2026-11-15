# Show the preview large from the import review

- **Status:** Done (2026-11-15)
- **Origin:** user, 2026-11-14 ("Clicking the larger preview in the import review should show the image large.")
- **Related:** [import-full-size-preview.md](import-full-size-preview.md), [previews-from-bundles.md](previews-from-bundles.md),
  [../desktop-app.md](../desktop-app.md), [../importer.md](../importer.md)

## What

The import review shows the chosen mod's preview at the top of its details, as a square picture
(`ImportReviewPage`, `DetailsPictureSize`), from the mod's thumbnail and cut to fill the square.
So the whole image, and its detail, cannot be seen anywhere in the review: not to check that the import chose the
right image, nor what a preview extracted from the game files looks like.

Clicking that picture should show the image large.

## To work out

- How it is shown: over the page (closed by a click or Escape) or in a window of its own; the whole image fitted to the
  space, and whether it can be zoomed to its full size.
- That it loads the full image, not the thumbnail, and only when opened.
- Whether the mod details page in the library gets the same.

## Decided and done (user, 2026-11-15)

- Over the page: the whole preview fitted to the page (no zoom) over the dimmed backdrop, fading in as the other
  pictures do; a click anywhere or Escape closes it. Not chosen: zooming to full size, or opening the file in Windows'
  image viewer.
- It reads the preview's file (found or created) only when opened. A preview without its small picture (one Windows
  cannot read) does not open.
- Not on the library's details page: it shows the preview large already, and the preview editor sets how it shows.

`ImportReviewViewModel` has `LargePreview` with its show and close commands; `ImportReviewPage` puts the overlay over
its rows (the page's padding moved onto the rows, so the overlay covers the whole page) and gives it the Escape key.
