# Fetchable resources

Data the Api fetches from this public repository while it runs, so it stays current without a new release of the
suite. The Api reads each file at the `fetchable-resources` tag, which is moved to the newest commit whenever a file here
changes; a file changed on a branch reaches nobody until the tag is moved.

| File | What it is | Fetched by |
|---|---|---|
| `ships.json` | The game's ships and their skins: ids, names (English, Japanese), the skins' painting keys and kinds; see `Planning/api.md`, "Ship catalog" | `ShipDataRefresher`, at start and every six hours (`ShipData` settings) |
