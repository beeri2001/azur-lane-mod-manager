# The import should take the full-size image as the preview

- **Status:** To do
- **Origin:** user, 2026-10-13 ("the preview images chosen for the mods are currently the small ones, not the full-size ones")
- **Related:** [preview-image-display-settings.md](preview-image-display-settings.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [importer-format-detection.md](importer-format-detection.md), [importer-real-world-problems.md](importer-real-world-problems.md)

## What

When a mod directory has more than one image, the import takes the small one as the mod's preview
(`ModDirectoryReader.ChoosePreview` in `Shared/AzurLaneModManager.Importing`): an image named "p", "preview" or
"*-pic" wins, and otherwise the smallest file. That was chosen because the preview is fetched for every mod when
syncing to the phone. The other images are reported as ignored (`ImportIssueReason.NonPrimaryPreview`).

Many mods come with both: a small "p.png" and the full-size artwork. "Lion Default" has a "p.png" of 1.2 MB
(1027 x 902) next to a "Lion Default.png" of 9.6 MB; "Amagi (CV) Throne of Fallen Petals" in the minori pack has a
"p.png" of 2.5 MB (1850 x 1380) next to a "tiancheng_cv_2.png" of 17.5 MB.

## Wanted (user, 2026-10-13)

The import should no longer pick the smallest image. The full image is better for the mod details page, which shows
the preview large as its background, and zooming in on it (see
[preview-image-display-settings.md](preview-image-display-settings.md)) then has more to work with.

## To work out

- **The new rule:** the largest image, or the full-size one recognised some other way (by its pixel size, not its
  file size; by not being named like a small preview). And what a mod directory with several full-size images gets.
- **Mods already imported** keep their small preview until they are imported again.
- **If it makes the apps slow** (user, 2026-10-13): look at making the preview smaller automatically, by resizing the
  image. The places a bigger file costs: the sync downloads every mod's preview, the phone stores it, and the library
  decodes one per card while scrolling. One way would be a small version for the cards next to the full one for the
  details page.
