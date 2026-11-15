# Name the desktop app's startup jobs as jobs

- **Status:** Open, later (user, 2026-11-15)
- **Origin:** user, 2026-11-15: a name like `FetchAndLoadCharacterCatalog` sounds like the job that an `IStartupWork` is,
  more than `CharacterCatalogLoading`

## What

The desktop app's six startup jobs (`IStartupWork`) are named as nouns: `ShipCatalogLoading`, `CharacterCatalogLoading`,
`CreatedPreviewCleanup`, `ErrorLogCleanup`, `FailedUploadDatabasePreparation` and `ModServerSearch`. Rename all six
together to say what each does as a job (for example `FetchAndLoadCharacterCatalog`), so they stay alike.
