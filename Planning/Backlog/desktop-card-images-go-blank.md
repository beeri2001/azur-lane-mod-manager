# Cards in the desktop app's library lose their image

- **Status:** Done (2026-11-15)
- **Origin:** user, 2026-11-14, while going through the apps after the text review
- **Related:** [import-full-size-preview.md](import-full-size-preview.md), [preload-preview-images.md](preload-preview-images.md),
  [replace-collection-views.md](replace-collection-views.md), [../desktop-app.md](../desktop-app.md)

## What

With 5 mods in the library, the user filtered on "essex", cleared the filter, opened "Vicksburg - Dazzling Diva of
the Raceway" and went back: two cards ("Essex Retrofit" and that one) then showed no image, though all showed one
when the page opened.

UI Automation showed the two cards' image views laid out empty (no size), with the letter placeholder hidden: the
cards still had their preview, the image views had no picture.
The mod server served both card images fine.

## Why

`ModLibraryViewModel.CreatePreviewSource` gives each card a `UriImageSource` without MAUI's cache (with the cache, a
card filtered out and shown again stayed empty on Windows).
Every time the list builds a card's view again (filtering, coming back from the details page), the image is
downloaded again; a download that is cut off, likely when a view is swapped while it loads, leaves the view empty, and
as the card's source did not change, nothing loads it again.

## Decided (user, 2026-11-14)

Cache the images on disk: the desktop app downloads each card image (or the preview of a mod without one) once into a
cache directory in its data directory, named by mod and revision, and gives the cards the local file.
A view built again then reads a local file, and nothing is downloaded twice; the Android app shows its previews from
files the same way.
Images of older revisions and of mods no longer in the library are deleted, as the created previews are.

Not chosen: keeping the images in memory (hundreds of MB for a large library, the full previews of mods without a
card image), and having the image load its source again when it ends without a picture (treats the symptom).

## Done (2026-11-15)

`CardImageCache` (in `DesktopApp.ApiIntegration`, directory `Images`) downloads a card's picture once into `card-images`
in the data directory (setting `CardImagesDirectory`), named by mod id, revision and kind (card image or preview), with
the extension of the image's type; a download is written under a name of its own first, so one cut off never looks kept,
and pictures asked for while they download are downloaded once.
The library shows the card's letter until the file is there (a changed card keeps its earlier picture), then the file;
a failed download shows the letter, and the next load tries again.
After each load, the files of older revisions and of mods no longer in the library are deleted.
