# Paste a mod's preview from the clipboard

- **Status:** To do
- **Origin:** user, 2026-10-20
- **Related:** [../desktop-app.md](../desktop-app.md) (step 4, the mod's details page and its edits),
  [preview-editor-fixes.md](preview-editor-fixes.md)

## What

On a mod's details page in the desktop app, the preview's card gets a button "Paste from clipboard": an image on the
clipboard (a screenshot, an image copied from a browser or an image editor) becomes the mod's new preview, as if it had
been chosen from a file. Today a new preview can only be chosen as a file.

What it needs:

- Reading an image from Windows' clipboard, and writing it as an image file the details page can send (PNG, for
  example), the same way a chosen file is: the edit replaces the preview, the placement starts in the middle, and a new
  card image is made from it.
- The button is always shown, and enabled only while the clipboard holds an image (user, 2026-10-20); Windows says
  when the clipboard changes, so it follows without polling.
- Ctrl+V on the page does not paste a preview (user, 2026-10-20).
- The details page already replaces the preview from a file (`ReplacePreviewAsync` in `ModDetailsViewModel`), so the
  clipboard's image is written as a PNG in a temporary directory of the app and handed to it, then deleted once sent.

- An image file copied in the Explorer (on the clipboard as a file, not as an image) counts too, as if it had been
  chosen (user, 2026-10-20).
