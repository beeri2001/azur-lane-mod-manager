# A cancellation token instead of the details page's show counter

- **Status:** To do
- **Origin:** user, 2026-11-09, reading `ModDetailsViewModel`
- **Related:** [mod-details-page-touches.md](mod-details-page-touches.md)

## What

The desktop app's `ModDetailsViewModel` counts the mods it is given (`_showNumber`, raised in `Show` and `ShowCopy`), so
answers from the mod server that arrive after the page moved on (the taken names, where the mod's directory is, a save's
result) are dropped. A `CancellationTokenSource` per shown mod, cancelled when another mod is shown and when the page is
left, does the same and also stops the requests that are no longer needed.

## Open points

- The answer's main-thread callback still checks the token before applying it: an answer can be queued just before the
  cancel.
- A save is only checked against the token, never cancelled by it: a save stopped halfway is not wanted.
