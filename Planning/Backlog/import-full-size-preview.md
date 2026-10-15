# The import should take the full-size image as the preview

- **Status:** Done (2026-10-13, checked on the phone 2026-10-15)
- **Origin:** user, 2026-10-13 ("the preview images chosen for the mods are currently the small ones, not the full-size ones")
- **Related:** [preview-image-display-settings.md](preview-image-display-settings.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [importer-format-detection.md](importer-format-detection.md), [importer-real-world-problems.md](importer-real-world-problems.md), [export-and-import-own-format.md](export-and-import-own-format.md), [../importer.md](../importer.md)

## What

When a mod directory had more than one image, the import took the small one as the mod's preview
(`ModDirectoryReader.ChoosePreview` in `Shared/AzurLaneModManager.Importing`): an image named "p", "preview" or
"*-pic" won, and otherwise the smallest file. That was chosen because the preview is fetched for every mod when
syncing to the phone. The other images are reported as ignored (`ImportIssueReason.NonPrimaryPreview`).

Many mods come with both: a small "p.png" and the full-size artwork. "Lion Default" has a "p.png" of 1.2 MB
(1027 x 902) next to a "Lion Default.png" of 9.6 MB; "Amagi (CV) Throne of Fallen Petals" in the minori pack has a
"p.png" of 2.5 MB (1850 x 1380) next to a "tiancheng_cv_2.png" of 17.5 MB.

## Wanted (user, 2026-10-13)

The import should no longer pick the smallest image. The full image is better for the mod details page, which shows
the preview large as its background, and zooming in on it (see
[preview-image-display-settings.md](preview-image-display-settings.md)) then has more to work with.

## Done (2026-10-13)

**The rule: the largest image file in the mod (or variant) directory is the preview, whatever its name.** The names
"p", "preview" and "*-pic" no longer count, and the constants for them are gone. The other images are still reported
as ignored.

Why the file size and not the name: in the user's mod library (1,615 mod directories with an image, 1,396 of them
with two or more) "the largest file" and "the largest file that is not named like a preview" pick almost the same
images (13.9 GB against 13.6 GB in total), and the simple rule also gets a directory right where "p.png" is the
larger one ("Unicorn Oath"). The file size is what the planner already knows; it does not open the images, so it
does not know their size in pixels.

What it does not solve: a directory with several full-size images still gets one of them (the largest), and an image
that is no artwork at all can win ("Suffren Default" has a "Screenshot_1.png" and a "pt.png" larger than its
"*-pic.png"). The user picks another one in the desktop app's import screen, once that exists.

**Mods already imported** keep their small preview until they are imported again.

## What it costs (measured 2026-10-13)

In the user's library the full-size image is about 2.5 times as large as the old choice:

| Rule | Median | 90% under | Largest | All mods together |
|---|---|---|---|---|
| Old (named like a preview, else the smallest) | 3.0 MB | 6.2 MB | 25 MB | 5.8 GB |
| New (the largest image file) | 7.9 MB | 15.1 MB | 56 MB | 13.9 GB |

On MuMu, with the same 25 mods imported under the old rule (64 MB of previews), under the new rule (207 MB) and
without previews, one run each, a Release build, the library's first opening:

| | No previews | Small | Full-size |
|---|---|---|---|
| Library page appears after the tap | 0.25 s | 0.25 s | 0.25 s |
| Previews all shown, after the page appeared | - | 0.4 s | 0.75 s |

No dropped frames in any of the three, and the first sync took about 10 seconds each time (over the local machine,
so that says little). The user tried the full-size catalog on MuMu: "definitely not a problem", and scrolling "works
nicely". A Debug build is much slower to open the page (about 1.2 s, also without previews), which is the build and
not the previews.

On the phone (2026-10-15, the same three catalogs, a Release build, portrait, one run each):

| | No previews | Small | Full-size |
|---|---|---|---|
| First sync of the 25 mods, over Wi-Fi | about 11 s | about 14 s | about 17 s |
| Library page appears after the tap | 0.3 s | 0.3 s | 0.3 s |
| Previews all shown, after the page appeared | - | 0.4 s | 0.4 s |

The frames the page drops while opening are not the previews' doing: the run without previews dropped the most
(68%, against 50% and 58%), which is the page on MAUI 10.0.20. With a 10.0.90 build the user scrolled the
full-size library: the images take "a bit longer to load, but it's not that bad". Each card's image only starts
loading when the card comes on screen, so while scrolling the cards show empty and the image pops in a moment later;
the mod details page does the same. Showing them without popping in is its own item:
[preload-preview-images.md](preload-preview-images.md) (the details page fades its preview in since 2026-10-15).

So nothing is resized. The costs that stay are space and download: about 5.7 MB more per mod on the Api and on the
phone.

## Open

- If the cards become too slow with many more mods, a small version for the cards next to the full one for the
  details page: resized by the Api, or the mod's own small image when the import keeps it (the idea in
  [export-and-import-own-format.md](export-and-import-own-format.md)). Since 2026-10-15 the likely way: the preview
  editor saves the card's crop as a small image (see
  [preview-image-display-settings.md](preview-image-display-settings.md)).
- **Storage** when many mods are synced: see [phone-storage-limits.md](phone-storage-limits.md).
