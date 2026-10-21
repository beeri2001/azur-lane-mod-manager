# The back button in the desktop window's title bar

- **Status:** Done 2026-10-21 (step 7.6 of [../desktop-app.md](../desktop-app.md))
- **Origin:** user, 2026-10-17, while testing the import
- **Related:** [../desktop-app.md](../desktop-app.md), [desktop-window-edge-line.md](desktop-window-edge-line.md)

## What

While a page is pushed (a mod's details, the import review, the credits), Windows shows a back arrow of its own in the
title bar. It is not in the style of the rest of the app. The pages that need a way back bring their own (the details
page's round back button, the review's Cancel), so the title bar's arrow is not needed.

Decided (user, 2026-10-21): the title bar's back arrow is hidden; every pushed page brings its own way back. Step 7.6
of [../desktop-app.md](../desktop-app.md).

## Done

- MAUI shows the arrow from the toolbar's `BackButtonVisible`, which it sets while a page is pushed, also when the page
  hides its navigation bar. `MauiProgram` changes that mapping (`ToolbarHandler.Mapper.ModifyMapping`) so the arrow
  always stays hidden.
- Tried in the Windows Sandbox: no arrow on a mod's details page, the preview editor and the credits page, and each
  page's own back button still goes back. The import review has its Cancel.
- The details page's and the preview editor's `OnBackButtonPressed` went with it: the arrow was the only thing on
  Windows that raised it. Leaving with changes still asks first, by the page's back button and the sidebar.
