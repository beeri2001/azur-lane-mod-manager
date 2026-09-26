# Move the importing into its own project

- **Status:** Idea
- **Origin:** user's ToDo comment, 2026-09-25
- **Related:** [api.md](../api.md)

## What

The import code (`Api/AzurLaneModManager.Api/Importing`: the formats, the discovery types and `ModImporter`) should become
a separate project, `AzurLaneModManager.Api.Importing`.

## Open points

- `ModImporter` uses `ModLibraryStorage` from the Api project, so the new project needs either an interface for the
  storage (implemented in the Api) or the storage moves out too.
- The `import` and `remove` commands would keep being wired in `Program.cs`.
