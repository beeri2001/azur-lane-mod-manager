# Keep the phone's install state when its catalog's schema changes

- **Status:** Done (2026-11-06): the catalog and the desktop app's failed uploads are migrated (EF Core migrations)
  instead of recreated or refused
- **Origin:** the whole-project review, 2026-11-05; the user chose to do it before the first release, as nothing is
  released yet and every device runs the same build
- **Related:** [installed-outdated-state.md](installed-outdated-state.md),
  [fetched-resources-and-older-versions.md](fetched-resources-and-older-versions.md),
  [../domain-model.md](../domain-model.md) ("Install state")

## What

The phone's catalog database was recreated empty when a new build changed its schema (`recreateWhenSchemaChanges` in
`MauiProgram`), because it is a copy of the Api's catalog that the next sync fills again. But the same database holds
the install state (`ModInstallState` and the files each install wrote), which exists only on the phone. A recreate
forgot which mods are installed and what they wrote, while the files stayed in the game.

## Decided (2026-11-06)

- Migrations for every database that holds what exists nowhere else, instead of a database of its own for the install
  state: the user expects every kept database to need migrations eventually. The install types stay in the shared
  `Mods` project.
- EF Core migrations, generated from the model, over hand-written SQL steps: EF writes the SQL, including SQLite's table
  rebuilds. `dotnet-ef` is a local tool of the repository (`dotnet-tools.json`), so its version follows EF Core's.
- Migrated: the mod catalog (one set for the Api's and the phone's, as they share the context) and the desktop app's
  failed uploads (the uploads it can continue). Recreated: the ship catalog, a copy of fetched data.
- A file of the last version before the migrations (catalog 10, failed uploads 11) is adopted as having had the first
  migration, whose tables are exactly the same; an older file without migration history, and a file with migrations
  the build does not know, are refused and left as they are.
- A mod the sync removes still loses its install state with it, as before; files left in the game stay a matter of
  their own.
- Before a database is migrated, it is copied to `<file>.bak`: on SQLite a migration can take several transactions, so
  one that is cut off can leave the tables half changed, and a generated migration can lose data (a rename that EF
  takes for a dropped and an added column). Each generated migration still has to be read before it is committed.

## Done (2026-11-06)

- `SqliteDatabase` takes a `SchemaChangeHandling` (`Recreate` or `Migrate`) in place of the `recreateWhenSchemaChanges`
  flag; `ModCatalogOptions` and the flag of `AddModCatalog` are gone.
- `InitialCreate` migrations in `Mods.Data/Migrations` and `DesktopApp.Uploads.Data/Migrations`, with a design-time
  context factory in each project; `Microsoft.EntityFrameworkCore.Design` is a private build-time package there.
- `SqliteDatabase` backs a file up with SQLite's backup before it adopts or migrates it, and leaves a new or up-to-date
  file alone.
- The tests: a migrated database's tests fail on a model change without a migration (in place of the tables
  fingerprint), adopt a file created before the migrations with its rows, and refuse an older file and one of a newer
  build.
- A refused file throws a `DatabaseRefusedException` with its reason, and is no longer only logged: the Api answers the
  catalog's routes 503 and its tray icon says why, the phone's sync and library line say so, and the desktop app's
  library and failure dialog do (2026-11-06). A test fails when a migration drops a table or column that is not in the
  database's `ApprovedDrops`.
- Checked on MuMu with a Release build (so with the trimmer) installed over the earlier build: its version 10 catalog,
  with a mod marked installed and the file its install wrote, was adopted, and the app still showed the mod as
  installed. That catalog's columns were in another order than a new one's (the same columns, types and indexes);
  EF and its table rebuilds go by name, so this does not matter.
