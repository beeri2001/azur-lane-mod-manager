# Image display settings for the previews

- **Status:** Idea, wanted, no priority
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
