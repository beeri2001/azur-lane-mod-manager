# Closing the desktop app during an import loses the failed mods

- **Status:** Open (bug): found in the code, not yet reproduced in the app
- **Origin:** found 2026-12-03, while writing the feature pages
- **Related:** [continue-unfinished-uploads.md](continue-unfinished-uploads.md)

## What

A mod that fails to import is kept on this PC, with its edits, to check again. When the desktop app is closed before the
import ends, the mods that failed until then are not kept. The mods the import had not finished are lost the same way.

## Cause

`ModUploadService.UploadAsync` collects the results and calls `FailedUploadService.KeepAsync` only once, after the last
mod. Closing the app ends the process before that, and nothing asks or waits.

## Open points

- Keep each failed mod as soon as it fails. `KeepAsync` also unmarks the mods being uploaded, so the two steps must be
  split.
- Keep the mods that have not been sent yet too, or ask before closing while an import runs, or both. Asking could share
  its code with [closing-with-unsaved-mod-details.md](closing-with-unsaved-mod-details.md); a crash or a forced end only
  leaves what was kept already.
- The draft of a mod cut short stays on the mod server. It is listed under the unfinished uploads and can only be
  dropped there, not continued.
