# A section of the desktop app slides in again when the user comes back to it

- **Status:** Open (bug): the cause is known; every fix tried failed, the one left was turned down for now (user,
  2026-11-14)
- **Origin:** user, 2026-11-14
- **Related:** [dotnet-11.md](dotnet-11.md), [desktop-app.md](../desktop-app.md)

## What

Each section of the sidebar is a `NavigationPage` of its own, swapped in as the `FlyoutPage`'s `Detail` by
`SectionNavigator`. A section in which the user opened a page and went back (a mod's details, for example) slides in
when the user comes back to it from another section. A section without a page change shows at once, so sections come in
two different ways.

## Cause

On Windows a `NavigationPage` is a WinUI `Frame`. The frame keeps the transition of its last navigation, and a page in
it plays that transition each time it is loaded, not only right after the navigation. A section put back as the
`Detail` is loaded again, so its last page change plays again:

- a section that only showed its first page: MAUI navigated without animation, the kept transition is "suppress";
- a section after a push or pop: the kept transition is MAUI's slide.

The frame's `ContentTransitions` and a `NavigationThemeTransition`'s default are only used when no transition is kept,
and the kept one can only be replaced by another navigation of the frame. MAUI never navigates again when a section
shows again.

## Tried (2026-11-14)

- Clearing the frame's `ContentTransitions` before the section shows: no change (it was empty to begin with).
- Giving the frame a `NavigationThemeTransition` whose default is `SuppressNavigationTransitionInfo`: no change.
- MAUI 11.0.10 on .NET 11: no change.
- A push and pop without animation while the section is hidden, so "suppress" is kept: the push never finished, as MAUI
  on Windows waits for the new page to be loaded, and the window stopped switching sections.

## Open

- What would work: navigate without animation within a section (pages no longer slide in or out), or the same push and
  pop just before leaving the section, which shows an empty page for a moment on every switch. Both turned down for now.
- Look again after a MAUI update, or report it to MAUI: it hands the frame an animated transition that WinUI keeps and
  plays again.
