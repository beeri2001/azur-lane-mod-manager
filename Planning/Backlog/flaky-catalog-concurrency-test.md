# Microsoft.Data.Sqlite's connection pool can hand one connection to two callers (a flaky catalog test)

- **Status:** Done (2026-10-16): updated to 10.0.13, which has the fix; 30 full test runs without a failure
- **Origin:** seen while running the new `ModInstaller` tests many times ([automated-tests.md](automated-tests.md))
- **Upstream issue:** [dotnet/efcore#39008](https://github.com/dotnet/efcore/issues/39008), "SQLite pool activation can
  lend the same connection to two live owners", fixed in Microsoft.Data.Sqlite **10.0.13**
  ([PR #39009](https://github.com/dotnet/efcore/pull/39009), [release/10.0 backport #39012](https://github.com/dotnet/efcore/pull/39012))
- **Related:** [sqlite-default-timeout-shortens-retries.md](sqlite-default-timeout-shortens-retries.md),
  [modinstaller-conflict-race.md](modinstaller-conflict-race.md)

## What we saw

`ModCatalogDatabaseTests.InitializesAFreshDatabaseSafelyUnderConcurrentFirstUse` (a fresh database, 24 callers released
at once: a third read the mods, a third count them, a third upsert a mod; ten times) failed in about one full test run in
ten, always in `ModCatalogStore.UpsertModAsync`, with one of these errors:

- `SQLite Error 1: 'cannot start a transaction within a transaction'` (while saving)
- `SQLite Error 1: 'SQL logic error'` (while saving)
- `SQLite Error 5: 'database is locked'` (while closing the connection)
- `ObjectDisposedException: Cannot access a disposed object` (while reading)

Run on its own, the test never failed (40 runs); it needed the rest of the suite running beside it.

## The cause

A race in Microsoft.Data.Sqlite's connection pool (the .NET library under EF Core's SQLite provider; SQLite itself is
fine, and other EF Core providers have their own pooling). When two connections to the same database are opened at the
same moment, the pool can give both of them the **same native SQLite connection**: in
`SqliteConnectionInternal.Activate` it marks a pooled connection as active before it records its new owner, and in that
small window a second open can reclaim the same connection. Two callers then use one native connection at the same time,
so the second `BEGIN` fails with "cannot start a transaction within a transaction", and the error text can be overwritten
by the other thread (the plain "SQL logic error"). Affected: at least 10.0.11 and 10.0.12, which we use (through
`Microsoft.EntityFrameworkCore.Sqlite` 10.0.12). The fix swaps the two steps and ships in 10.0.13, which is not on NuGet
yet (2026-10-06: the newest 10.0 release is 10.0.12, and 11.0 is at RC 1). The upstream workaround is `Pooling=False`.

**How it was pinned down:** a throwaway console repro (in a session scratchpad, not in the repo) that runs the test's
pattern through the real `ModCatalogStore` and logs the *first* error of a failing iteration. It failed rarely (about 1 in
150 to 1 in 400 iterations, only with heavy activity on the machine, such as the test suite running beside it), and the
first error was always EF Core's `BEGIN` in `SaveChanges` failing with SQLite error 1 in WAL mode, with no earlier error
in that iteration: one connection used by two callers, exactly as #39008 describes.

**Not our code:** every `ModCatalogStore` call opens its own context and connection, as Microsoft's documentation asks
("create and open a new instance of SqliteConnection whenever you need to access the database"). The library hands the
same underlying connection out twice.

**It can happen in the apps too**, not only in tests: it needs two catalog operations that open a connection at the same
instant, for example an install's state change and `VerifyInstalledAsync` on the phone, or two requests in the Api. Rare,
but real, and the failing operation throws.

## Related upstream issues

- [dotnet/efcore#38854](https://github.com/dotnet/efcore/issues/38854): `ObjectDisposedException` ("Object name:
  'SQLitePCL.sqlite3'") while the pool prunes connections; fixed only for 12.0. Probably our "disposed object" error,
  which only showed up while the tests still called `SqliteConnection.ClearAllPools()`.
- [dotnet/efcore#39082](https://github.com/dotnet/efcore/issues/39082): a `ROLLBACK` that SQLite rejects can return a
  connection with an open transaction to the pool (10.0.11 and 10.0.12); needs an authorizer that rejects rollbacks,
  which we do not use, so probably not ours.

## What was tried first (wrong lead)

The first theory was that the tests' `SqliteConnection.ClearAllPools()` calls (which clear the pools of every database
in the process) took connections away from other tests running in parallel. The fixtures were changed to clear only
their own database's pool (`CatalogConnectionPool.Clear`, `ApiTestHost.ClearOwnConnectionPool`), but the test kept
failing at the same rate (2 in 30 runs), so that was not the cause. Clearing only the own pool is still the right thing
for tests (a global clear can trigger #38854), so the change is kept.

## Decision (2026-10-06)

Our code stays as it is: no `Pooling=False` or other workaround for a library bug. Until the fix is out, the rare failure
can happen (in the test and, rarely, in the apps) and is left to error.

The option that was not chosen: turning pooling off for the catalog (`Pooling=False` in `AddModCatalog`) until the update.

## Done (2026-10-16)

`Microsoft.EntityFrameworkCore.Sqlite` updated from 10.0.12 to 10.0.13 (in `AzurLaneModManager.Mods.Data`), which brings
Microsoft.Data.Sqlite 10.0.13 with the fix; our code needed no change. The full test suite then ran 30 times in a row
without a failure; `ModCatalogDatabaseTests` ran on the fixed library in every run (before, about one full run in ten
failed). #38854 is only fixed in 12.0, but it only showed up while the tests cleared every pool, which they no longer
do.
