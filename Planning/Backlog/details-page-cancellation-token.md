# A cancellation token instead of the details page's show counter

- **Status:** Done (2026-11-09)
- **Origin:** user, 2026-11-09, reading `ModDetailsViewModel`
- **Related:** [mod-details-page-touches.md](mod-details-page-touches.md)

## What

The desktop app's `ModDetailsViewModel` counts the mods it is given (`_showNumber`, raised in `Show` and `ShowCopy`), so
answers from the mod server that arrive after the page moved on (the taken names, where the mod's directory is, a save's
result) are dropped. A `CancellationTokenSource` per shown mod, cancelled when another mod is shown and when the page is
left, does the same and also stops the requests that are no longer needed.

## Done (2026-11-09)

- **A `CancellationTokenSource` per shown mod** (`_showCancellation`) replaces `_showNumber`. `Show` and `ShowCopy`
  cancel the earlier one, and the reads of the taken names and of where the mod's directory is pass its token on;
  `TakenNameReader.ReadForModAsync` and `ModCatalogClient.GetModsAsync` take a token for that (the library passes none).
  The `TakenNameReader` tests pass theirs (`TestContext.Current.CancellationToken`, which xUnit's analyzer asks for once a
  method takes a token; user, 2026-11-09).
- **The answer's main-thread callback still checks the token** before applying it: an answer can be queued just before
  the cancel.
- **A save is only checked against the token**, never cancelled by it: a save stopped halfway is not wanted.
- **Leaving the page cancels nothing.** The page can be left three ways (its back button, a delete, the sidebar) with no
  single point the view model sees, and the page and its view model live as long as the app: an answer that arrives
  after leaving fills the page that is not shown, and the next mod shown cancels and resets it anyway.

## The same in other places (2026-11-09, user)

Four more counters dropped late answers of background work; each is now a `CancellationTokenSource` (a cancelled one is
not disposed, as work that was given its token may still hold it), which also stops the work.

- **`ReviewPictureCreator`** (`_runNumber`, `_thumbnailRunNumber`): leaving an import review stops creating previews
  from the bundles (`BundlePreviewCreator` checks the token within a preview, `Parallel.ForEach` before each) and the
  small pictures (between pictures). The small pictures remember the token they were started with, so showing the page
  again does not start them twice.
- **`ImportReviewViewModel`** (`_reviewNumber`): a new or left review stops reading the taken names
  (`TakenNameReader.ReadForNewModsAsync` takes a token) and a re-import still reading its directory (`ImportPlanner.Plan`);
  the re-import's question is only checked against the token.
- **`ModDetailsPreview`** (`_catalogPreviewNumber`): loading the mod server's preview stops when another mod is loaded or
  a save changes the preview (`ModCatalogClient.GetPreviewAsync` takes a token).
- **`UpdateCheckService`** (`_checkNumber`): a later check cancels the request of the one it overtakes, under the lock;
  `Dispose` cancels a running check.

Counters that stay: `ModDetailsPreview._clipboardCheckNumber` (a quick local check with nothing to stop), and
`ApiSearchState`'s and `MobileApiDiscovery`'s search ids, which name the searches Android's discovery calls back for
rather than drop late answers.
