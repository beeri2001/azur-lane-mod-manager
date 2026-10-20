# Fixes and a larger zoom for the preview editor

- **Status:** To do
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

## Open

- For 4: confirm the cause (the enlarged image's bounds over the tab bar), and keep the image from taking input outside
  its frame.
