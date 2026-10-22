# A table of Azur Lane's ships

- **Status:** To do; where the data comes from is decided in outline, the specifics are not
- **Origin:** user, 2026-10-21, as the step after the bundle research
- **Related:** [bundle-contents-research.md](bundle-contents-research.md), [determine-ship-from-files.md](determine-ship-from-files.md)

## What

A table of the game's ships, so a mod's "ship" field can refer to one instead of being free text. Per ship: its file
name (the key the game's bundles use, such as `amagi`), its English name and its Japanese name. Variants are ships of
their own (`amagi` and `amagi_cv`); retrofits probably too, as their file names differ, or a "has retrofit" flag
instead (not decided).

## Decided (user, 2026-10-22)

- The ship names are not in the game's bundles. The table is data of our own, in a shape of our own, committed here.
- The Api fetches the current version of that data by itself (by tags or releases; to be worked out).

## Open points

- The shape of the data: per ship or per skin (a skin key such as `duyisibao_2` belongs to one ship), and which fields
  besides the names.
- Retrofits: ships of their own or a flag.
- How the Api learns of a new version and fetches it, and how the apps get it from the Api.
