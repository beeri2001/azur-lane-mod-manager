# Fetched resources and older versions of the suite

- **Status:** Open: not looked at yet; no temporary changes or quick fixes for this (user, 2026-11-05)
- **Origin:** user, 2026-11-05, while planning new fields in `ships.json`
- **Related:** [ships-reference-data.md](ships-reference-data.md), [ship-list-lags-behind-the-game.md](ship-list-lags-behind-the-game.md),
  [update-check.md](update-check.md), [version-match-check.md](version-match-check.md), [../api.md](../api.md) ("Fetchable resources", "Ship catalog")

## What

Every installed version of the Api fetches the same files in `FetchableResources/`, at the `fetchable-resources` tag. When
the tag moves, a user still on an older version gets the newest files too. What if that version cannot read them?

## How it works now

Read from the code on 2026-11-05, not tried with an older version.

| Change in a newer `ships.json` | What an older Api does |
|---|---|
| A field is added | Ignores it and works |
| A required field is removed or renamed | Refuses the whole file and keeps its stored copy |
| A new value of an enum field, such as a skin's `kind` | Refuses the whole file and keeps its stored copy |
| The file is refused on a fresh install | Has no ships: `GET /ships` answers none |

The apps get their ships from `GET /ships` and only use an Api of their own build, so only the Api reads the file. A refused
file is logged, and nothing tells the user.

## Open points

- The apps keep working on a refused file, but the ship and skin lists stop being updated. New skins are then unknown, which
  hinders importing and editing mods, so the user has to update at some point.
- **The user has to be told (user, 2026-11-05):** show that we recommend updating because the ship and skin lists can no
  longer be updated, and that this hinders importing and editing mods. It has to reach the apps from the Api, which is the
  only one that knows. Look at this together with [update-check.md](update-check.md).
- Whether more is necessary at all, such as only adding to a file, or a new file for a change an older version cannot read.
