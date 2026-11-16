# Organize the files in the projects' roots into subdirectories

- **Status:** Done (2026-11-15): the crowded shared and test projects have subdirectories, with namespaces that follow them
- **Origin:** user, 2026-11-15: "Lots of projects have a ton of files in their root, create sub-directories to organize
  them."
- **Related:** [mobile-services-structure.md](mobile-services-structure.md) (Done: the mobile app's services were split
  into projects; the user prefers a project of its own for an isolated feature over a subdirectory)

## What

Many projects keep most of their files directly in their root directory, so what belongs together is hard to see. The
most files in a root (2026-11-15, `.cs` and `.xaml`):

| Project | Files in its root |
|---|---|
| `Tests/Shared/AzurLaneModManager.Importing.Tests` | 32 |
| `Tests/AzurLaneModManager.Tests.Support` | 23 |
| `Shared/AzurLaneModManager.DisplayedTexts` | 21 |
| `Shared/AzurLaneModManager.ApiSearch` | 15 |
| `Shared/AzurLaneModManager.AzurLaneFiles` | 12 |
| `Tests/Shared/AzurLaneModManager.Mods.Tests` | 11 |
| `Shared/AzurLaneModManager.Ships`, `.Progress`, `.Mods` | 10 each |
| `Shared/AzurLaneModManager.Characters`, `.Progress.Ui` | 9 each |

## To decide

- The subdirectories per project, grouped by what the files are about (for example a reader, its data types and its
  exception), and whether a namespace follows each subdirectory, as it does in the projects that have them.
- Where a group is an isolated feature, whether it becomes a project of its own instead (the user's earlier preference).
- The order: the non-test projects first (user, 2026-11-15), starting with `DisplayedTexts`, `ApiSearch` and
  `AzurLaneFiles`; the test projects after them. One project per commit, each building and passing all tests.

## Decided (user, 2026-11-15)

- **Only the files move:** each file's namespace follows its subdirectory, and the files that use a moved type get the
  `using` they need (also for a `<see cref>`); no other code changes.
- **`DisplayedTexts` stays as it is:** its files are the parts of one partial class, `DisplayableText`, which must share
  one namespace.
- **Projects with eight files or fewer in their root stay as they are** when those files belong closely together
  (`MobileApp.ModSync`, `MobileApp.ModInstall`, `Api.FetchableResources`, `Mvvm` and smaller).
- **Commits:** all the projects together, or one per application, not one per project.

## Done (2026-11-15)

| Project | Subdirectories |
|---|---|
| `ApiSearch` | `Discovery`, `Identity`, `Connection`, `Addresses` |
| `AzurLaneFiles` | `Files`, `Processes` |
| `Progress` | `Steps`, `Snapshots` |
| `Progress.Ui` | `Views`, `ViewModels` |
| `Mods` | `Files`, `Directories` |
| `Ships` | `Fetching`, `Skins` |
| `Characters` | `Fetching` (not `Data`: `AzurLaneModManager.Characters.Data` is a project) |
| `Tests.Support` | `Catalogs`, `Bundles`, `ShipsAndCharacters` |
| `Mods.Tests` | `Classification`, `MetadataFiles`, `Validation`, `Previews`, `Directories`, as in `Mods` |
| `Importing.Tests` | `Layouts`, `Bundles`, `ShipsAndCharacters`, `Previews`, `Reviewing` |
