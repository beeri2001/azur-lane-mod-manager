# Importing mods of characters that are not ships

- **Status:** Open: to research whether the ship list's data holds these characters
- **Origin:** user, 2026-11-15, importing a directory of skins and paintings that also held two characters of the
  game's story and events that are not ships
- **Related:** [ship-list-lags-behind-the-game.md](ship-list-lags-behind-the-game.md),
  [ships-reference-data.md](ships-reference-data.md), [../importer.md](../importer.md)

## What

The game has characters that are not ships (for example the Project Identity Explorer, painting keys `tansuozhe…`, and
TB, `linghangyuan…`). The ship list has only ships, so the importer finds no skin for their paintings: it makes such a
mod a story painting, without a ship, and marks it to check (`ManualReviewReason.StoryPainting`).
That is not wrong, but the review cannot name the character, and cannot tell such a mod from the skin of a ship newer
than the ship list.

One character's paintings can also use several keys (`tansuozhe1_*`, `tansuozhe21_*`, … `tansuozhe32_*`), and the
review may show them as several mods although they came from one directory and belong together.

## Decided so far (user, 2026-11-15)

- **Naming the characters:** when the data the ship list is provided from also holds these characters (their names and
  painting keys), they are kept in the database next to the ships, and the importer looks a painting up there when no
  ship has it. When that data does not hold them, this needs more research first.
- **One mod per character:** only when the game itself links a character's paintings together (as it links a ship's
  skins); otherwise each stays a mod of its own. Its preview is then as hard as a dual-form skin's: one picture does
  not show every painting.

## To work out

- Whether that data holds the characters, and whether the game links one character's paintings.
- What category such a mod gets: a story painting, or one of its own.
