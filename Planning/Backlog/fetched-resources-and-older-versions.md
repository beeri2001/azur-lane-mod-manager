# Fetched resources and older versions of the suite

- **Status:** Done (2026-11-06): see "Decided" and "Done"; how to publish a new ship list faster is apart from this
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

## Decided (user, 2026-11-06)

- **A format number, and tolerant reading.** `ships.json` gets a `format` number (a file without one is format 1), and
  `ShipDataReader` knows the highest format it reads. A higher one is refused as too new (a typed exception), not as
  not valid. New fields and new values keep the format: a skin kind the build does not know is read as a new
  `ShipSkinKind.Unknown` (which the code treats as an ordinary skin), and a feature it does not know is left out. Only
  removing or renaming a field, or changing what one means, raises the format. A higher format is only published at the
  `fetchable-resources` tag after a release that reads it.
- **A copy read with unknown values is read again after an update.** The ship catalog keeps, with the data's version,
  whether the copy had values its build did not know; such a copy is replaced by the next fetch even of the same version.
  The phone stores that flag with its copy and follows the same rule, so it copies the list again too. The ship catalog's schema version goes
  up (it is only a copy, so it is recreated).
- **The Api reports what it cannot read.** `IFetchableResource` gets a typed too-new exception and
  `FetchableResourceOutcome` a `TooNew`; the refresher remembers which resources were too new at their last fetch, and
  `LatestVersion` (only ever added to) lists them, by names defined in `ApiContract`.
- **Updating is recommended, not optional.** As long as the Api is kept up to date it can read the newest fetched files,
  so a newer version is shown in orange (`Status.Warning`) as "Update recommended", in place of the light blue of
  2026-10-22, and the setting to skip a version ([skip-newer-version.md](skip-newer-version.md)) is removed. Nothing is
  blocked: the apps keep working on an older version.
- **The notice.** When the Api cannot read a fetched file, the update card, the mod server card and Settings > About
  add that the ship and skin lists can no longer be updated, which hinders importing and editing mods; the desktop import
  review shows a short line. Without a newer release (only possible on a development build, given the publishing rule
  above) it says that this version can no longer update the lists, without recommending an update.
- How to publish a new ship list faster ([ship-list-lags-behind-the-game.md](ship-list-lags-behind-the-game.md)) is
  later, apart from this.

## Done

- **Reading** (`ShipDataReader`): `format` up to `ShipDataReader.HighestFormat`, a higher one refused with
  `ShipDataTooNewException`; an unknown kind is `ShipSkinKind.Unknown`, an unknown feature is left out, and either sets
  `ShipData.HasUnknownValues`. The shape is in
  [../../FetchableResources/ships.json.shape.md](../../FetchableResources/ships.json.shape.md).
- **Reading again** (`ShipCatalogStore.HoldsCurrentCopyAsync`, schema 4): the Api and the phone replace a copy read
  with unknown values even when its version has not changed.
- **The Api** (`FetchableResourceOutcome.TooNew`, `TooNewResourceService`): `LatestVersion.TooNewResources` lists the
  fetched files that were too new, by `FetchableResourceNames`.
- **The apps** (`UpdateStatus.IsShipListTooNew`): a newer version is orange, "Update to v1.2 recommended" on the update
  card and "Update recommended" on the mod server cards. A ship list the Api can no longer read gives the update card
  the hint "Can no longer update the ship and skin lists" (orange also without a newer version), the mod server cards
  the same hint when there is no newer version, a "Ship and skin lists" row under Updates in Settings > About that
  says what it means, and a line in the desktop import review. The skip setting is removed
  ([skip-newer-version.md](skip-newer-version.md)).
- Not seen in the apps yet: no published file is too new.
