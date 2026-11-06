# Fixes and a larger zoom for the preview editor

- **Status:** Done 2026-10-20 (step 7.2 of [../desktop-app.md](../desktop-app.md))
- **Origin:** user, 2026-10-20, while testing the import of exported mods on their PC (a Debug build)
- **Related:** [../desktop-app.md](../desktop-app.md) (step 5, the preview editor), [../domain-model.md](../domain-model.md)
  ("Preview image")

## What

Four things the user found in the desktop app's preview editor:

1. **Scrolling does not zoom on the "Details page" tab.** Scrolling over the image does nothing there.
2. **A zoom of up to 5 instead of 3.** Some previews are very large, and the card especially wants to zoom in quite a
   bit. `ModPreviewPlacement.MaximumZoom` is shared: the Api refuses a placement outside its limits (edits and, since
   step 6, drafts), the export's metadata file is checked against it, and the phone shows the zoom. Raising it changes no
   stored data, but the apps and the Api have to agree on it.
3. **Reset goes back to nothing.** It puts the tab's values back to centred at a zoom of 1; the user expects it to go
   back to the placement the editor opened with (the mod's saved one).
4. **The tabs cannot always be clicked.** Editing Duisburg (default), the "Details page" button could not be clicked.
   The user's guess: the zoomed-in image still takes clicks where it is clipped and not shown, over the button.

Decided (user, 2026-10-20): Reset goes back to the saved placement only; there is no separate way back to the centre.
All four are done before the desktop app is called complete.

## Done

1. The wheel zooms the tab that shows, anywhere over the editor's dark area (its `WheelGestureRecognizer` moved from
   the card's square to that area); before, only the card's square had it.
2. `ModPreviewPlacement.MaximumZoom` is 5, for the editor, the Api's checks and the metadata file alike.
3. Reset puts the tab that shows back to the mod's saved placement.
4. The cause was as guessed: an image laid out larger than its frame (the card's, cut off by `CroppedImageView`, and the
   details page's, enlarged by `Scale`) still took the clicks where it was cut off. The images now take no input
   (`InputTransparent`); `CroppedImageView`'s area behind its image has a transparent background, so a drag on the card
   still starts, over the card only.

Tried in the Windows Sandbox (recorded) on Duisburg (Default): the card zoomed to 5 with the wheel, then the "Details
page" tab clicked; the wheel zoomed the details page over its image and over the empty area; Reset went back to the
saved zoom on both tabs; dragging the card still moved it.
