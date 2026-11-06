# Paste a mod's preview from the clipboard

- **Status:** Done 2026-10-20 (step 7.3 of [../desktop-app.md](../desktop-app.md))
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
- The details page already replaces the preview from a file (`ReplaceAsync` in `ModDetailsPreview`, the page's preview), so the
  clipboard's image is written as a PNG in a temporary directory of the app and handed to it, then deleted once the edit no longer uses it.

- An image file copied in the Explorer (on the clipboard as a file, not as an image) counts too, as if it had been
  chosen (user, 2026-10-20).

## Done

- `ClipboardImageReader` reads Windows' clipboard: whether it holds a picture or an image file (by its extension, the
  ones the preview's picker offers), and the image as a file. A copied file is that file itself, and is preferred when
  both are there (a browser's image can come as both); a picture is written as a PNG to `PastedImageStorage`, a
  directory in MAUI's cache.
- The preview's card has "Paste clipboard" under "Choose file" (shorter than the first idea's "Paste from clipboard",
  so the two are about as wide and the text beside them has room; user, 2026-10-20), dimmed while the clipboard holds no image; it follows
  the clipboard's `ContentChanged` and is checked again when a mod's page opens. A pasted picture says "From the
  clipboard."; it goes through `ReplaceAsync` as a chosen file does. There is no Ctrl+V.
- A pasted picture's file is deleted once the edit no longer uses it (saved, discarded, another mod, or the preview
  replaced or removed); what an earlier run left is deleted when the app starts.
- A clipboard another program holds open (a clipboard manager, right after a copy) is tried again a few times; only
  the latest check of the clipboard sets the button.
- The card's buttons were renamed with it (user, 2026-10-20): Replace is "Choose file", as the game files' "Choose
  files", and Edit position is "Change preview display", a blue button across the bottom of the card.
- Left as it is: the app does not keep a second copy of itself from starting, and a second copy's start deletes the
  pasted pictures of the first; an unsaved pasted preview there then cannot be saved. Rare, as one copy runs at a time.
- Tried in the Windows Sandbox (recorded): dimmed with text on the clipboard, enabled once a picture was copied, the
  picture pasted, then a copied image file pasted (the picture's file deleted), a picture again and saved: the card
  image was made from it and its file deleted.
