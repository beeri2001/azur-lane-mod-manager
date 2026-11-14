# Show the preview large from the import review

- **Status:** Open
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
