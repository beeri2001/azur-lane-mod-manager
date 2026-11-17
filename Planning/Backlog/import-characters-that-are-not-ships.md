# Importing mods of characters that are not ships

- **Status:** Done (2026-11-15): the three characters are fetched in a list of their own; the importer makes a
  character's paintings one character painting of that character, and each outfit one of its own, named after the
  character and without a check
- **Origin:** user, 2026-11-15, importing a directory of skins and paintings that also held two characters of the
  game's story and events that are not ships
- **Related:** [ship-list-lags-behind-the-game.md](ship-list-lags-behind-the-game.md),
  [ships-reference-data.md](ships-reference-data.md), [../importer.md](../importer.md)

## What

The game has characters that are not ships (for example the Project Identity Explorer, painting keys `tansuozhe…`, and
TB, `linghangyuan…`). The ship list has only ships, so the importer finds no skin for their paintings: it makes such a
mod a story painting (now a character painting), without a ship, and marks it to check.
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

## Found (2026-11-15)

The data the ship list is provided from holds these characters, apart from the ships:

- **Three characters:** TB (`linghangyuan…`), Navi (`lingyangzhe…`) and the Explorer (`tansuozhe…`), with their names
  in English and Japanese (TB, ナビゲーター, スカベンジャー), the names the game shows.
- **All their paintings linked to them:** the character's stages (`tansuozhe1_1`, `…21_1`, `…22_1`) and endings
  (`…31_1`, `…32_1`, `…32_3`), each with a second version (`…_2`). Every key of the imported directory belongs to its
  character; `tansuozhe21_2` is a real painting, the `_2` version of stage 21.
- **One outfit each, sold as a skin:** `linghangyuan3_2` "Data Set: My Countless Selves", `lingyangzhe3_2` "Imp of the
  Bathtub" and `tansuozhe_2` "Closeness on a Holiday", under groups that are not ships.
- **Not part of this item:** other characters of the story (and story versions of ships) are units with one painting
  each.

## Decided (user, 2026-11-15)

- **Names:** the names the game shows: TB, Navi, Explorer.
- **A table of their own:** the characters are kept apart from the ships in the database, as the game keeps them.
- **One mod per character:** the data links all of a character's paintings, so they are grouped into one mod.

## Done (2026-11-15)

- **The data:** `FetchableResources/characters.json` (see its `characters.json.shape.md`), a fetchable file of its own
  with its own version, so a change to the ships or the characters does not make the apps read the other again. Each
  character has its id (the game's group of its outfits, 990001 to 990003, which no ship has), its names, its main
  painting, its paintings and its outfits. The Api keeps them in a character catalog of its own (`characters.db`) and
  serves them at `GET /characters`; the desktop app reads them, and the phone keeps a copy, as they do the ships (see
  `api.md`, "Character catalog").
- **In the apps:** `CharacterService` holds the characters as `ShipService` holds the ships, and
  `ShipAndCharacterService` puts both into one `ShipAndCharacterIndex`. The importer, the search and the names on the
  cards and details pages read that index from the service, which they get injected (since 2026-11-17, see
  [inject-the-ship-and-character-index.md](inject-the-ship-and-character-index.md)).
- **The importer:** a bundle of a character's painting belongs to the character's main painting, so a character's
  paintings in one directory are one mod; an outfit is a group of its own, as a ship's skin is. Such a mod is a
  `character-painting`, gets its character's id among its ships or characters, and needs no check; it is named after the
  character (`Explorer`, `Explorer - Closeness on a Holiday`) where the importer names mods. A painting the data does
  not list on its own is a character painting to check, as before; next to the character's known paintings in one mod
  it goes with them, as a bundle no skin has does in a ship's skin. On the real download: the Explorer's 11 paintings,
  five mods to check before, are one mod; both outfits are linked to their character.

Decided (user, 2026-11-15, after a first version that kept the characters in `ships.json` and the ship catalog):

- **Their own file, projects and services:** the characters are fetched, stored, served and synced apart from the
  ships (`AzurLaneModManager.Characters` and `.Characters.Data`), and `AzurLaneModManager.ShipsAndCharacters` holds
  the shared index.
- **The name `Character`**: a character of the game that is not a ship; TB is also a secretary of the home screen, so it
  is not only the story's.
- **The category is `character-painting`** (`story-painting` before; migrations rewrote the mod catalog's and the
  failed uploads' values), with `ManualReviewReason.CharacterPainting`.
- **The link is the mod's `ShipOrCharacterIds`** (`ShipIds` before, renamed everywhere, with migrations for the mod
  catalog and the failed uploads, and the metadata file's key `shipOrCharacterIds`): the characters' ids are no ship's,
  so the apps name the character, find it in search and show it on the cards. A name not known shows as "#30311".
- **Outfits are mods of their own**, as a ship's skins are: they are sold and named on their own, and come in
  directories of their own.
- **The preview** is chosen as for any mod (an image named after the mod or character, or one created from a
  painting); a mod of many paintings shows one of them.

## Left for later

- Done (2026-11-15): the ship picker (the import review, the details page) did not offer the characters, and its title
  said "Ship" over a character. It is the ship or character picker now: it offers the characters to any mod but a skin, a
  character painting holds one ship or character, and the title says "Ship", "Character" or "Ships and characters"
  (decided with the user, 2026-11-15).
