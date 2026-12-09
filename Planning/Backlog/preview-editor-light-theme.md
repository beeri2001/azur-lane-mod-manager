# The preview editor has no light theme

- **Status:** Done (2026-12-08): the preview editor and the details pages of both apps follow the app's theme
- **Origin:** user, 2026-12-06: the preview editor is always dark; look into a light theme for it as well
- **Related:** [preview-editor-fixes.md](preview-editor-fixes.md),
  [preview-editor-landscape-result-off-screen.md](preview-editor-landscape-result-off-screen.md)

## What

The desktop app's preview editor (`PreviewEditorPage`, with `CropOverviewView`) looked the same in the light and the
dark theme: it used the `Details` colours of `AppPalette`, made for the mod details pages. Those pages lie over the
mod's preview image, so they are dark in both themes on purpose: the image is darkened where the text sits. The editor
does not lie over the image in that way, so its page, tabs, panel and the area its frames lie on could follow the app's
theme like the other pages.

## Done (2026-12-07)

- The editor's colours moved out of `AppPalette.Details` into a group of their own, `AppPalette.Editor`, with a light
  and a dark colour each: the page, the area the frames lie on (a quiet grey in the light theme), the panel, the tabs'
  track, the back and Reset buttons, the texts, the frame lines, and the text that says why saving failed. The dark
  colours are the ones the editor had.
- The selected tab's label is white on the accent in both themes; the other tab's follows the theme.
- The views of the details page (the phone frames on the Details page tab and the 9:20 and 20:9 results) use the
  details page's colours, as they show how that page will look; at first those were dark in both themes (see below).
  The cards drawn in the landscape views use the details page's card colour instead of the tabs' track.
- The card views and the whole image keep no background of their own, so they lie on the area and the panel in both
  themes; the whole image is still faded outside the card's part.
- Tried and dropped: the card's grey behind the card views and the whole image, and behind the image in the views of
  the details page (as the Android app has it); both looked worse in the editor.
- Checked in the Windows Sandbox in both themes, on both tabs, and with the theme changed while the editor is open.

## Also done: the details pages of both apps (2026-12-08)

While testing the editor, the user asked for the details pages to follow the theme as well, first the desktop app's,
then the Android app's.

- In the light theme the page is white, and the fades along the image's right edge and its bottom go into white; the
  name and the line under it are dark.
- The cards are a light grey, slightly see-through, with white text fields and file rows; the chips and buttons, the
  texts, the changes bar, the problems card and the card with the delete button have light colours of their own. The
  round back button over the image stays as it is.
- The light colours are in `AppPalette.Details`, next to the dark ones, with names ending in `Light`.
- The outline Windows draws around a focused ship button follows the theme.
- The Android app's details page has the same light colours, also for the fades it alone has (behind the back button,
  and behind the head and the cards in portrait); the clock and the icons in the status bar are dark over the white
  page.
- The editor's views of the details page, which were dark in both themes, now use the same light colours.
- `Details.ScrimLight` is now `ScrimFaint`, so its light variant is not called `ScrimLightLight`.
- Checked by the user on their PC and on MuMu, in both themes.
