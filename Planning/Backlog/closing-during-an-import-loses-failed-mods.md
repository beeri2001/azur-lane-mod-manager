# Closing the desktop app during an import loses the failed mods

- **Status:** Built (2026-12-03), covered by a test, not tried in the app yet
- **Origin:** found 2026-12-03, while writing the feature pages
- **Related:** [continue-unfinished-uploads.md](continue-unfinished-uploads.md)

## What

A mod that fails to import is kept on this PC, with its edits, to check again. When the desktop app is closed before the
import ends, the mods that failed until then are not kept. The mods the import had not finished are lost the same way.

## Cause

`ModUploadService.UploadAsync` collects the results and calls `FailedUploadService.KeepAsync` only once, after the last
mod. Closing the app ends the process before that, and nothing asks or waits.

## Done

- `ModUploadService` keeps each mod's result right after its upload (`FailedUploadService.KeepResultAsync`), with a
  test.
- Mods not sent yet are still lost; the app asks before it closes
  ([closing-with-unsaved-mod-details.md](closing-with-unsaved-mod-details.md)).
