# Load the preview images before they are shown

- **Status:** To do, after the MAUI update ([update-maui-to-10-0-90.md](update-maui-to-10-0-90.md)); the way for the
  mod details page is chosen
- **Origin:** user, 2026-10-15, after the import started taking the full-size image as the preview
- **Related:** [import-full-size-preview.md](import-full-size-preview.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [ui-appear-animations.md](ui-appear-animations.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

The previews are full-size images since 2026-10-13 (about 8 MB each, often more). MAUI only starts reading and
decoding an image when it is on screen:

- **The mod details page** binds its image to the preview's path, so the page opens empty and the image pops in a
  moment later (user: "It's not that bad, but a bit slow").
- **The mod library's cards** start loading their image when they scroll into view, so while scrolling the cards show
  empty and the images pop in a little later.

## Wanted (user, 2026-10-15)

"For the detail-screen could we load the image before opening the form somehow, so that does open with the image
already loaded?"

## Decided: load first, then open (user, 2026-10-15)

- A tap on a card's "i" first decodes the preview, scaled down to the screen's size, in the background; the page
  opens when it is done, with the image already there.
- The wait has a limit (about half a second), so a tap never feels dead: when the limit runs out, the page opens
  anyway and the image fades in when it is ready (a tween in the page's code-behind, see
  [ui-appear-animations.md](ui-appear-animations.md)).
- The shape, to work out in detail when it is built:
  - A small preview-loading service in the mobile app. The library's view model asks it to load a preview before it
    opens the page; the view model knows only "load this preview", the Android image type stays in the service.
  - The details page's code-behind takes the decoded image from that service and puts it into its image, instead of
    MAUI loading the file again from the XAML binding.
- The other way, opening at once and only fading the image in, was not chosen: it looks calmer but does not bring
  the image sooner.

## Open

- The library's cards: load the next rows ahead while scrolling, or fade the images in; part of this item.
- Measure on the phone how long a full-size preview takes to decode, to set the limit.
- Built on MAUI 10.0.110 (updated 2026-10-15), because MAUI's image loading may behave differently than on 10.0.20.
