# A failed revert of an edit hides why the edit failed

- **Status:** Done (2026-11-06): the catalog's failure is kept and the failed revert logged; a directory left half
  reverted is not repaired
- **Origin:** the review of the refactor branch `refactor/review-rule-fixes`, 2026-11-06
- **Related:** [design-rule-review.md](design-rule-review.md)

## What

When the Api saves an edit of a mod (`ModEditService`) or a draft's changed details (`ModDraftService`), it first
changes the mod's directory (`ModLibraryStorage.ApplyEdit`) and then the catalog. When the catalog cannot be changed, a
`catch` puts the directory back with `ModLibraryStorage.RevertEdit` and throws the exception again.

`RevertEdit` can throw too (an `IOException` or `UnauthorizedAccessException`, for example when another program holds
the renamed directory). The revert's exception then replaces the catalog's, so:

- the client gets an unexpected failure (500) instead of the response for the actual cause;
- the directory is left half reverted, while the catalog still describes the mod as it was before the edit.

This is not a regression: before the revert existed, a failed catalog change left the directory edited.

## Decided (2026-11-06)

- The catalog's (or the draft store's) exception is thrown, and a revert that fails too is logged as an error with the
  directory, so the client gets the response for the actual cause.
- A directory left half reverted is not repaired: it needs the catalog and the revert to fail at the same moment, and a
  repair when the Api starts would need a record of the moves, since the files an edit added have no backup to find them
  by. The log says which directory to look at.
- No automated test: the services and stores are concrete, so making both the catalog and the revert fail would need a
  trigger in the catalog, a denied directory (Windows only) and a log capture in the test host, for a `try`/`catch`.

## Done (2026-11-06)

- `ModEditService` and `ModDraftService` revert through a `RevertFiles` that logs a failed revert instead of throwing it.
- Still as before: when `ModLibraryStorage.ApplyEdit` fails and its own undo of the steps done so far fails too, the
  undo's exception is thrown; both are file failures, so the client gets the same answer (files in use).
