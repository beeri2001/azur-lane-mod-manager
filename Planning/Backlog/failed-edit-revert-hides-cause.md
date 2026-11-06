# A failed revert of an edit hides why the edit failed

- **Status:** Open (2026-11-06): noted, not planned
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

## Open points

- At least keep the original exception (for example log the revert's failure and throw the original, or throw both in
  an `AggregateException`).
- Decide whether a directory left half reverted should be found and repaired later, for example when the Api starts.
