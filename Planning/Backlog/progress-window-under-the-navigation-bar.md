# The progress window sits under Android's navigation bar

- **Status:** Done (2026-12-06): the progress window and its pill keep clear of the system bars and the camera cutout
- **Origin:** 2026-12-06, on the phone, while testing the library check: the bottom of the progress window was under
  the navigation bar's buttons
- **Related:** [central-progress-service.md](central-progress-service.md)

## What

The page template (`ProgressWindowResources`) lays the progress window over every page. The template's grid has
`SafeAreaEdges="None"`, so a page can fill the whole screen with a background or a dimming. The window had `None` as
well, so nothing kept it clear of the system bars: on a phone that draws the app behind its navigation bar, the window
and the pill sat partly under it, just above the screen's bottom edge.

## Done (2026-12-06)

- `ProgressWindow` has `SafeAreaEdges="Container"`: the window and the pill stay above the navigation bar in portrait,
  and beside it in landscape, where the bar is at the side. The grid still covers the whole page and lets touches
  through.
- Sliding out still hides the window and the pill completely: nothing shows in the strip behind the navigation bar.
- Checked on the phone in portrait (the window, the pill, and both sliding out) and in landscape (the pill).
