# Show the preview images without popping in

- **Status:** Done (2026-10-15): the mod details page fades its preview in when it is loaded, instead of it popping
  in; checked on MuMu and the phone. The library's cards wait for the preview editor
- **Origin:** user, 2026-10-15, after the import started taking the full-size image as the preview
- **Related:** [import-full-size-preview.md](import-full-size-preview.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [ui-appear-animations.md](ui-appear-animations.md), [preview-image-display-settings.md](preview-image-display-settings.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

The previews are full-size images since 2026-10-13 (about 8 MB each, often more). MAUI only starts reading and
decoding an image when it is on screen:

- **The mod details page** bound its image to the preview's path, so the page opened empty and the image popped in a
  moment later (user: "It's not that bad, but a bit slow").
- **The mod library's cards** start loading their image when they scroll into view, so while scrolling the cards show
  empty and the images pop in a little later.

## How MAUI loads the images (10.0.110)

MAUI hands a file image to Glide, which decodes it at the size of the image on screen and keeps that smaller copy in
its memory and disk caches. Only the first showing of a preview decodes the full file; later showings at the same size
come from the cache.

## The details page: fade the preview in (user, 2026-10-15)

First asked for: "For the detail-screen could we load the image before opening the form somehow, so that does open
with the image already loaded?" That was built first: a tap waited for the preview, at most half a second, and the
preview faded in only when it took longer. Seen on MuMu, the user chose the fade for every opening instead: "I think I
prefer the fade in. Have the detail page open immediately, then fade the image in when it's loaded."

Built (2026-10-15):

- `PreviewImageLoader` (mobile app, `Services`) loads a preview in the background through Glide, like MAUI's own
  images, so Glide's caches still serve a preview that was shown before. It is scaled down to cover the screen in
  portrait, which also covers landscape after a rotation. It keeps the preview it loaded last.
- The details page's code-behind asks it for the mod's preview when the page appears and puts it into its image
  itself; the XAML no longer binds the image to the preview's path. A preview that is loaded already (the same mod
  opened again) shows at once; otherwise the page opens without it and the preview fades in when it is loaded
  (`AppAnimations.ImageFade`, 250 ms, a tween from the code-behind, see [ui-appear-animations.md](ui-appear-animations.md)).
- When a sync replaces the preview while the page is open, the page shows the new one.
- The library's view model is unchanged: it does not wait for anything.

Checked on MuMu (Release build): the page opens at once; a mod opened for the first time has its preview fade in while
the page slides up; opening another mod afterwards does not show the previous mod's image first; the same mod again
shows its preview at once.

Checked on the phone (Release build, 2026-10-15), the same three openings: the page slides up with the preview fading
in while it slides (about 0.3 s from the start of the slide to the full image), no earlier mod's image shows first,
and the same mod again shows its preview at once.

## The cards: with the preview editor (user, 2026-10-15)

Not part of this item. The first scroll is slow because every card decodes a full-size file; the fix is a small card
image, which the desktop app's preview editor can make from the card's crop (see
[preview-image-display-settings.md](preview-image-display-settings.md)). Until then the cards stay as they are.
