# The preview editor's landscape result is cut off

- **Status:** Done (2026-12-06)
- **Origin:** user, 2026-12-06 ("The landscape preview in the preview-editors is off the screen")
- **Related:** [preview-editor-fixes.md](preview-editor-fixes.md),
  [preview-image-display-settings.md](preview-image-display-settings.md)

## What

The desktop app's preview editor (**Mod library** > a mod > **Edit preview**) shows the result of the placement under
**Result**: the card, the portrait details page and the landscape details page.
The landscape result, added in d28c2b1, ran off the panel's right edge at every window size: the panel is a fixed 260 wide,
and the three results in one row needed 326 (100 + 64 + 138, plus two gaps of 12).

The portrait and landscape results can only show one screen shape: the phone's details page fills the page in portrait
and shows the image in a band of the page's width in landscape, so other screens show a little more or less of the image.

## What was done

- The card sits next to the portrait result, as tall as it, and the landscape result under both, as wide as the two together, so all three fit the panel; "Card", 9:20 and 20:9 are in italics under them, instead of their names.
- The portrait and landscape results (and the editor's large frames) are 20:9, the most common phone shape, with the shape in italics under them: 9:20 and 20:9.
- The landscape frames show the image in the Android app's band (from 10% to 66% of the width) with its left and right edge fading into the page and the cards over its right end, instead of on a background of their own with hard edges.
- The editor's frames, the panel and the results are no longer fixed sizes: they grow and shrink with the window and keep their shapes (`ShrinkToHeightView` narrows a frame or the results where the height runs out), and the whole image and the results share the panel's height.
- The line "Saving also creates the small image the mod cards show." and "square stays filled" in the Card tab's hint are removed.
- Checked in the Windows Sandbox on both tabs at the smallest window (1100 × 640), the screenshot size and a taller window: everything shows whole.
