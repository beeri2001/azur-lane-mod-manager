# The import review's Import button stays off after reconnecting

- **Status:** Built (2026-12-03), tried in the app
- **Origin:** found 2026-12-03, while writing the feature pages
- **Related:** [import-button-warns-of-mods-to-check.md](import-button-warns-of-mods-to-check.md)

## What

When the mod server is not connected as the import review opens, the review's Import button stays off, also after the
mod server connects. The only way on is to open the review again, which loses the edits made in it.

## Cause

`ImportReviewViewModel.ShowMods` keeps `_discovery.Api` in `_api` once. The review does not subscribe to
`ApiDiscoveryStateChanged`, so `_api` stays null, and `CanUpload` needs it. The note that the mod server is not
connected stays too, and the taken names and the disk's space are never read.

## Done

- `ImportReviewViewModel` follows `ApiDiscoveryStateChanged`: a mod server found while the review shows is used from
  then on, with its names and disk space. One that is lost stays until another is found.
