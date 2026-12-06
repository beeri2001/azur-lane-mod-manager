# Closing the desktop app loses unsaved mod details without asking

- **Status:** Open
- **Origin:** found 2026-12-03, while writing the feature pages
- **Related:** [closing-during-an-import-loses-failed-mods.md](closing-during-an-import-loses-failed-mods.md),
  [import-review-ends-without-asking.md](import-review-ends-without-asking.md)

## What

Leaving a mod's details with unsaved changes asks "Discard changes?", but closing the window does not: the app closes
and the changes are lost. Seen in the app.

## Cause

Nothing in the desktop app handles the window's closing. Only the navigation asks pages that are an
`ILeaveConfirmation`.

## Open points

- Ask when the window closes while a page in any section has something unsaved: a section keeps its pages while another
  one shows, so looking at the shown page is not enough. The preview editor's unsaved placement counts too.
- Decide whether an open import review counts as well.
- Windows shutting down and the app updating itself also end the app; check that the question does not block them.
