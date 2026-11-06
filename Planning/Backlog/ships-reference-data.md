# A table of Azur Lane's ships

- **Status:** Done (2026-10-28): the data, the Api fetching it into its own ship catalog and `GET /ships` are built
  (2026-10-23), both apps get the ships, and mods refer to them by id; the desktop app chooses them (2026-10-27). Left:
  the fetch works only once the repository is public (below)
- **Origin:** user, 2026-10-21, as the step after the bundle research
- **Related:** [bundle-contents-research.md](bundle-contents-research.md), [determine-ship-from-files.md](determine-ship-from-files.md),
  [../api.md](../api.md) ("Ship catalog"), [../domain-model.md](../domain-model.md) ("Ships")

## What

A table of the game's ships, so a mod's "ship" field can refer to one instead of being free text. Per ship: its id,
English name and Japanese name, and its skins, each with the key the game's bundles use (such as `gaoxiong_4`).

## Decided

- User, 2026-10-22: the ship names are not in the game's bundles. The table is data of our own, in a shape of our own,
  committed here. The Api fetches the current version of that data by itself (by tags or releases; to be worked out).
- User, 2026-10-23: two tables, ships and skins. Variants are ships of their own (`tiancheng` and `tiancheng_cv`); a
  retrofit is a skin of its ship (`z23_g` is a skin of Z23), as in the game's own data, so "has a retrofit" needs no
  flag. A skin's painting key is what lets a mod's ship be found from its bundles' names.
- User, 2026-10-23: the ships are a database of their own, keyed by the game's ids, not tables in the mod catalog; the
  never-filled `Character`/`CharacterSkin`/`SkinFile` tables were removed from the catalog (schema 8).
- User, 2026-10-23: the first step is the data, the Api's table and a route; the apps come later.
- User, 2026-10-23: nothing of the data is built into the Api. The Api fetches it from the public repository, at a
  moving tag, when it starts and every six hours, keeping what it has when that fails. Every file the Api fetches this
  way lives in `FetchableResources/`, under one tag, `fetchable-resources`.

## Done (2026-10-23)

- `FetchableResources/ships.json`: 693 ships and 2,092 skins, version `2026-10-23`.
- `AzurLaneModManager.Ships` (model, `ShipDataReader`) and `AzurLaneModManager.Ships.Data` (the ship catalog database);
  the Api fetches the file into its ship catalog when the version differs, and serves it on `GET /ships`. See
  [../api.md](../api.md), "Ship catalog".
- Both apps get the ships from `GET /ships`: the desktop app each time it finds the mod server, the phone into a copy of
  its own each time it finds the Api (user, 2026-10-23: both read `/ships`, the phone keeps a copy).
- A mod refers to its ships by id (`Mod.ShipIds`), the importer finds a skin's ship from its bundles, and the desktop
  app's import review and details page choose a mod's ships (2026-10-27); see
  [determine-ship-from-files.md](determine-ship-from-files.md).

## Open points

- The `fetchable-resources` tag is pushed (and holds the current `ships.json`, checked 2026-10-28), but an Api can only
  fetch the ships while the repository is public; it is private until the first release.
