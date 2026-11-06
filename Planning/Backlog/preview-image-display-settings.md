# Image display settings for the previews

- **Status:** Done (2026-10-20, step 5 of the desktop app, [desktop-app.md](../desktop-app.md)): the fixed card frame is a square (2026-10-13, see [mod-card-size-setting.md](mod-card-size-setting.md)); the Api keeps the placement and a card image, the desktop app's preview editor sets them, and both apps' cards show the card image and their details pages apply the zoom; open: where the placement is stored (below)
- **Origin:** user, 2026-09-26 ("I would like the cards and the detail page to show the preview in a manner that looks good, instead of the full image like now")
- **Related:** [mod-card-size-setting.md](mod-card-size-setting.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [keep-scroll-position-on-reload.md](keep-scroll-position-on-reload.md)

## What

The card and the mod-details page should show a mod's preview in a way that looks good, and not the whole image as it is now.
The idea: per mod, an "image display setting" that says how the picture is placed: moved and zoomed, set up by the user in the
desktop app (or the phone app), saved, and applied wherever the preview is shown. The card and the details page have their own
setting, because they show the picture in different shapes.

## Things to work out

- **Where it is stored.** It belongs to the mod (a small value next to the preview: zoom and offset), so it would be part of
  the catalog and synced like the rest, and the setting screen would be a screen in the desktop app and/or the phone app.
- **Portrait and landscape** differ a lot, so one setting per place may not be enough (a card is a different shape in a
  6-column landscape grid and in a 2-column portrait one). Positions could be stored relative to the picture (a fraction of its
  size) so they survive a different card size, with a setting per orientation only if that is not good enough.
- **How the image is shown until a setting exists.** A sensible default (fill the card and centre, or an automatic crop)
  before the user sets anything.
- **Editing.** Dragging and pinching a preview inside a frame with the shape of the card, with the details page's frame as a
  second one.
- **Cost.** The phone downloads the full image; showing a part of it is a display matter and does not need a new download.

## Decision (user, 2026-10-08)

- The editor is **primarily in the desktop app**; the mobile app applies the saved values (a phone editor may come later).
- The frames have one fixed aspect ratio in both apps, at every card size and orientation: **3:4 for the card** and
  **16:9 for the details page**. That is what makes one saved value look the same everywhere.
- Saved per mod, for the card and the details page separately: a centre point as a fraction of the image (0 to 1 across
  and down) and a zoom (1 = the image just fills the frame). Part of the mod's catalog data, synced like the rest.
- The frame is always filled: the image cannot be moved or zoomed out so far that empty space shows.
- Until a value is set, the image fills the frame and is centred.
- The editor (mocked up): drag to move, a zoom slider and the scroll wheel to zoom, a tab per frame, a thumbnail of the
  whole image with the visible part marked, and small previews of the card and the details page as the phone shows them.

## Change (user, 2026-10-09): the details page uses the preview as its background

The mod details page now shows the preview as the background of the whole screen (see
[main-form-ui-redesign.md](main-form-ui-redesign.md)), so it has no 16:9 frame any more. A screen has a different shape per
device and orientation, so one exact crop cannot fit them all.

- **The card is unchanged:** its 3:4 frame, with a saved centre point and zoom.
- **The details page saves only a focus point** (replaced 2026-10-13 by only a zoom, see below)**:** the spot of the image (a fraction across and down) that must stay in
  view. The image always fills the screen and is placed as close to centred on that point as it can be. Until it is
  set, the centre of the image.
- **The editor's "Details page" tab** becomes: tap or drag to set the focus point, with a portrait and a landscape preview
  side by side. The editor mockup still shows the old 16:9 frame; it is redrawn when the editor's turn comes.

## Change (user, 2026-10-13): the details page saves only a zoom

For the details page, save only a **zoom** per mod, and no position. A position is hard to get right for the details
page, because the page shows the image in a different shape per device and orientation: covering the whole page in
portrait, and whole in a band left of the cards in landscape (see [main-form-ui-redesign.md](main-form-ui-redesign.md)).

- **This replaces the focus point** of the 2026-10-09 change above: the image stays centred and the saved zoom
  enlarges it around its middle.
- **The zoom is mostly for landscape.** There the image is shown whole, so the character is quite small when the
  decoration around it takes up a lot of the image. Zooming in cuts the decoration off and shows the character larger;
  that cut is intended.
- **A character that is not in the middle of its image** probably does not need a position on the details page.
- **The card still needs both:** its saved centre point and its zoom, for its frame of one fixed shape.
- **The editor's "Details page" tab** is worked out when the editor is built.

## Change (user, 2026-10-13): the card's frame is square

Built as 3:4, the cards came out too upright, so the card's frame is a square (1:1) now; see
[mod-card-size-setting.md](mod-card-size-setting.md) for the comparison. Everything else about the card stays: one
fixed shape at every card size and orientation in both apps, a saved centre point and zoom, always filled. The editor's
"Card" tab and its small card preview use the square frame; the editor mockup still shows 3:4 and is redrawn when the
editor's turn comes. Wherever this file says 3:4 above, read square.

## Idea (user, 2026-10-15): the editor also makes a small card image

Since 2026-10-13 the preview is the full-size image (see [import-full-size-preview.md](import-full-size-preview.md)), so
the library's cards decode files of 8 MB and more the first time they are shown, which shows as lag while scrolling
(see [preload-preview-images.md](preload-preview-images.md)). User: "maybe this can be combined with the
preview-editor we will create for the desktop app later, because it could actually duplicate & edit the image so it can
use a smaller file?"

- The card's frame is the same square everywhere, so one crop fits every device and orientation: the editor can save
  the card's part of the image, at its centre point and zoom, as a small square image of its own (for example 512 by 512)
  next to the preview. It is synced like the preview, and the cards show it instead of the full image.
- The full image stays: the details page shows it, with its zoom.
- With that, the phone does not apply the card's centre point and zoom itself; the card image already is the crop.
- Open: every mod needs a card image before anyone has edited its crop, so a default one (filled and centred) has to be
  made by something: the import, or the phone when the preview arrives. Decided 2026-10-20 (user): the desktop app
  makes a centred one whenever it sends a preview (an import, a replaced preview); a mod already on the mod server
  shows its full preview until it gets one.

## Built so far

- 2026-10-20, the Api (step 5, part 1): `ModPreviewPlacement` and `HasCardImage` on a mod, the card image uploaded with
  a draft and an edit and copied with a duplicate, `GET /mods/{id}/card-image`; a card image goes with the preview it
  was made from ([api.md](../api.md), "The card image and the preview's placement").
- 2026-10-20, the desktop app's card image (step 5, part 2): made with Windows' imaging whenever the app sends a
  preview (an import, a replaced preview), at most 512 by 512, a JPEG or (with see-through pixels) a PNG; the library's
  cards show it, and the details page applies the details zoom.
- 2026-10-20, the editor (step 5, part 3): opened by Edit position on the preview's card of a mod's details page; the
  Card tab (drag, the wheel and a slider to zoom, Reset) and the Details page tab (the zoom, upright and sideways), the
  whole image with the card's part marked and the phone's small views; Save edits the mod with the placement and a new
  card image. The redrawn mockup's layout, with a square card and a details zoom.
- 2026-10-20, the phone (step 5, part 4): the sync downloads the card image (before the preview), the cards show it,
  and the details page applies the zoom; checked on MuMu.

## Open points

- **Where the placement is stored** (user, 2026-10-20: kept like this for now): `ModPreviewPlacement` is four columns
  of the mod's own row in `Mods` (an EF Core complex property), as every mod has exactly one and it is read and written
  with the mod. When more per-mod display data comes, move it to a table of its own (a row per mod, by the mod's id,
  deleted with it), which also lets a mod have none until it is set; that costs a join on every catalog read.
