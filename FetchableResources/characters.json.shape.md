# The shape of `characters.json`

The game's characters that are not ships, such as TB, Navi or the Explorer, with their paintings and outfits, as the Api
reads them (`CharacterDataReader`). The Api refuses the whole file when it breaks anything below, and keeps the copy it
has. It ignores a field it does not know.

## The format and older versions of the suite

Every installed version of the Api fetches the newest file, so a file has to stay readable by older versions:

- **Adding keeps the format.** A new field is ignored.
- **Anything else raises `format`:** removing or renaming a field, or changing what a field or value means. An Api that
  reads a lower format keeps its copy and tells the apps the file is too new for it, as it does for `ships.json`.
- **A higher format is only published after a release that reads it**, so a version that is kept up to date can always
  read the file.

## The file

| Field | Type | Required | What it is |
|---|---|---|---|
| `format` | whole number from 1 | No | The format of the file, see above; missing means 1. The Api reads up to `CharacterDataReader.HighestFormat` |
| `version` | text | Yes | The date and time the data was built, kept as long as the data does not change. The Api takes in a file only when this differs from what it holds |
| `characters` | list of characters | Yes | Every character of the game that is not a ship and has paintings of its own |

## A character

A character has many paintings (for the Explorer, its stages and endings), which the game links to it, and outfits that
are sold as a ship's skins are. A mod of a character has the character's id where a skin has its ship's, so the id is no
ship's.

| Field | Type | Required | What it is |
|---|---|---|---|
| `id` | number | Yes | The game's group of the character's outfits, such as 990003; unique over all characters, and no ship's id |
| `englishName` | text or null | No | The name on the English server, such as `Explorer`; missing when the character is not there |
| `japaneseName` | text or null | No | The name on the Japanese server; missing when the character is not there |
| `mainPaintingKey` | text | Yes | The painting the game shows the character with first; one of its `paintings`. Its paintings go by it together, as one mod |
| `paintings` | list of paintings | Yes | At least one; each is an object with only its `paintingKey`, such as `tansuozhe21_2` |
| `outfits` | list of outfits | No | Missing means none, null is refused. Each has its `paintingKey` (required), `englishName` and `japaneseName`; each is a mod of its own, as a skin is |

Every painting key, of a painting or an outfit, is unique over all characters, letter case ignored, and is no ship's
skin's.
