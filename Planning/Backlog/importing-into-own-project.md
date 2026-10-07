# Move the importing into its own project

- **Status:** Done (2026-09-26)
- **Origin:** user's ToDo comment, 2026-09-25
- **Related:** [api.md](../api.md), [import-and-remove-through-the-api.md](import-and-remove-through-the-api.md)

## What

The import code (the directory formats, the discovery types and `ModImporter`) was in the Api project. The question was how to
split it, since `ModImporter` uses `ModLibraryStorage` and the database.

## Done

Split by responsibility, so no storage interface was needed:

- **`AzurLaneModManager.Importing`** (new project at the repository root, references Core only, in the solution): "read a
  directory and describe the mods": `IModFolderFormat`, `TypedBundleFoldersFormat`, `LoadingBackgroundFilesFormat`,
  `DiscoveredMod`, `DiscoveredFile`, `DiscoveryResult`. The desktop app will use it to read the user's directory.
- **The Api keeps `ModImporter` and `ImportReport`** (`Api/AzurLaneModManager.Api/Importing`): "store this mod's files and
  add it to the catalog", which needs the library storage and the database.
- The `import`, `formats` and `remove` commands stay in `Program.cs` as test tools, now using the formats from the new
  project.

No behaviour change: `formats`, `import` (typed-bundles and loading-backgrounds, the test library gave 5 mods) and a second
`import` that skips everything all give the same results as before (checked on a scratch data directory).

Later (2026-10-06): the formats and the discovery types were removed, replaced by `ImportPlanner`
([../importer.md](../importer.md)), and `ModImporter` with the `import` and `remove` commands moved out of the Api into
the console app `AzurLaneModManager.Api.PrototypingApp`.
