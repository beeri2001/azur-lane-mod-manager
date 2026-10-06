# The catalog's `Default Timeout=5` shortens SQLite's own retries instead of adding them

- **Status:** Done (2026-10-06): the keyword is removed, so the catalog uses the library's 30-second default again
- **Origin:** found while investigating the flaky catalog concurrency test
  ([flaky-catalog-concurrency-test.md](flaky-catalog-concurrency-test.md))
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md) (the WAL fix that added the setting),
  `AzurLaneModManager.Data/ModCatalogServiceCollectionExtensions.cs`

## What

`AddModCatalog` opened the catalog with `Data Source=...;Default Timeout=5`. Its comment said the setting makes two
writers that collide "retry for a few seconds instead of ... throwing 'database is locked' straight away". That is not
what it does. In Microsoft.Data.Sqlite, `Default Timeout` is the command timeout in seconds (alias `Command Timeout`),
and its default is **30**. The library already retries a busy or locked error on its own until that timeout runs out
([connection strings](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/connection-strings),
[database errors](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/database-errors)). So the setting cut
the retry time from 30 seconds to 5; the retries themselves were there before it.

The WAL mode added in the same change is what actually helped on MuMu (readers and a writer no longer block each other).

## Done

- The `Default Timeout=5` keyword is removed from the connection string, back to the 30-second default: a write that
  has to wait behind another one on a slow device gets more time before it fails, and nothing needed the shorter limit.
- The comment in `AddModCatalog` now says what actually handles colliding writers (WAL mode plus the library's own
  retries).
- The flaky concurrency test turned out to have another cause (the pool bug in
  [flaky-catalog-concurrency-test.md](flaky-catalog-concurrency-test.md)), not the shorter timeout.
