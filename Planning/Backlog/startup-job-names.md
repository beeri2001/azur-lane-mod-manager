# Name the desktop app's startup jobs as jobs

- **Status:** Done (2026-11-15): the six jobs and their interface are named as jobs
- **Origin:** user, 2026-11-15: a name like `FetchAndLoadCharacterCatalog` sounds like the job that an `IStartupWork` is,
  more than `CharacterCatalogLoading`

## What

The desktop app's six startup jobs (`IStartupWork`) are named as nouns: `ShipCatalogLoading`, `CharacterCatalogLoading`,
`CreatedPreviewCleanup`, `ErrorLogCleanup`, `FailedUploadDatabasePreparation` and `ModServerSearch`. Rename all six
together to say what each does as a job (for example `FetchAndLoadCharacterCatalog`), so they stay alike.

## Done (2026-11-15)

Names chosen with the user:

| Before | Now |
|---|---|
| `IStartupWork` | `IStartupJob` |
| `ShipCatalogLoading` | `FetchAndLoadShipCatalog` |
| `CharacterCatalogLoading` | `FetchAndLoadCharacterCatalog` |
| `CreatedPreviewCleanup` | `CleanUpCreatedPreviews` |
| `ErrorLogCleanup` | `CleanUpErrorLog` |
| `FailedUploadDatabasePreparation` | `PrepareFailedUploadDatabase` |
| `ModServerSearch` | `FindModServer` (it also starts the mod server) |

The other notes use the new names.
