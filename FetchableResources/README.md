# Fetchable resources

Data the Api fetches from this public repository while it runs, so it stays current without a new release of the
suite. The Api reads each file at the `fetchable-resources` tag, which is moved to the newest commit whenever a file here
changes, with `Scripts/move-fetchable-resources-tag.ps1`; a file changed on a branch reaches nobody until the tag is moved. The Api fetches them all when it starts and
every six hours after, and before an import those it did not fetch in the last five minutes (`AzurLaneModManager.Api.FetchableResources`; see `Planning/api.md`, "Fetchable resources").

| File | What it is | Taken in by |
|---|---|---|
| `ships.json` | The game's ships and their skins: ids, names (English, Japanese), the skins' painting keys, kinds and features, and the link between two keys of one skin. Its fields and their values are in [ships.json.shape.md](ships.json.shape.md); how it is used is in `Planning/api.md`, "Ship catalogue" | `ShipCatalogService` |
| `characters.json` | The game's characters that are not ships, such as TB, Navi or the Explorer: ids, names (English, Japanese), their paintings' keys and their outfits. Its fields are in [characters.json.shape.md](characters.json.shape.md); how it is used is in `Planning/api.md`, "Character catalogue" | `CharacterCatalogService` |
