# The preview editor cannot show the whole image

- **Status:** Done (2026-12-09)
- **Origin:** user, 2026-12-08, testing the preview editor with a tall preview image: at 1x the card still looks
  zoomed in
- **Related:** [preview-editor-fixes.md](preview-editor-fixes.md)

## What

The smallest zoom was 1 (`ModPreviewPlacement.MinimumZoom`): the image was as large as it had to be to fill the place it
is shown in, without empty edges. When the image's shape differs a lot from that place, 1 already cut off a large part
of it. A tall image (about 2:3) on the square card lost a third of its height at 1, and on the upright details page
(9:20) a third of its width; a wide image lost its sides on the card. The user could not make the whole image show.

## What was done

- A zoom now goes below 1, down to the zoom at which the whole image fits its frame
  (`ModPreviewCrop.Factory.FindFittingZoom`: the smaller of the two shapes divided by each other). The stored placement
  accepts down to `ModPreviewPlacement.MinimumZoom` (0.2); each frame keeps a zoom from its own fitting zoom up. The
  default is `ModPreviewPlacement.DefaultZoom` (1), so existing placements do not change.
- Below 1 the crop is larger than the image on at least one side and is centred on it there (`ModPreviewCrop`); the
  centre point still moves the crop on a side where it is smaller than the image.
- The card image (`WindowsCardImageCreator`) leaves the edges the image does not reach see-through, which makes it a
  PNG; the cards show their quiet grey behind it, as for any see-through image.
- The details pages of both apps place the image with `PreviewZoomBehavior` (the shared Ui project): from 1 the image
  covers the frame, enlarged by the zoom; below 1 the whole image shows, as large as the zoom makes it, over the grey.
- The preview editor: the slider runs from the tab's own lowest zoom (rounded up to the hundredth) to 5, the frames
  show the grey in the empty edges, and the whole-image view shrinks the image until the card's part fits next to it.
  A saved zoom below the tab's lowest one stands at the slider's start without counting as a change.
- Checked in the Windows Sandbox (the editor, the card image, the library and the details page with a tall image at its
  lowest zoom, and switching tabs keeping each tab's zoom) and on MuMu in landscape (the synced card and details page).
  The Android app's details page upright was not checked on a device.
