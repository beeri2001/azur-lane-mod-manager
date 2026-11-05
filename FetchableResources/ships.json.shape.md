# The shape of `ships.json`

The game's ships and their skins, as the Api reads them (`ShipDataReader`). The Api refuses the whole file when it breaks
anything below, and keeps the copy it has. It ignores a field it does not know.

## The file

| Field | Type | Required | What it is |
|---|---|---|---|
| `version` | text | Yes | The date the data was built, kept as long as the data does not change |
| `ships` | list of ships | Yes | Every ship of the player, enemy and story copies left out |

## A ship

| Field | Type | Required | What it is |
|---|---|---|---|
| `id` | number | Yes | The game's id of the ship group, such as 30311; unique over all ships |
| `englishName` | text or null | No | The name on the English server; missing when the ship is not there |
| `japaneseName` | text or null | No | The name on the Japanese server; missing when the ship is not there |
| `skins` | list of skins | Yes | Its looks. A variant such as Amagi (CV) is a ship of its own; a retrofit is a skin of its ship |

## A skin

| Field | Type | Required | What it is |
|---|---|---|---|
| `id` | number | Yes | The game's id of the skin, such as 303114; unique over all skins |
| `paintingKey` | text | Yes | The name the game's bundles use, such as `gaoxiong_4`; unique over all skins |
| `kind` | text, one of a fixed list | Yes | `Default`, `Skin`, `Oath` or `Retrofit` |
| `englishName` | text or null | No | The name on the English server; missing when the skin is not there |
| `japaneseName` | text or null | No | The name on the Japanese server; missing when the skin is not there |
| `features` | list of text, each one of a fixed list | No | What the game says the skin has; see "Features". Missing means none, null is refused |
| `mainPaintingKey` | text or null | No | Only on the second key of a skin the game lists under two keys, such as `suweiaitongmeng_3`: the key the game calls the main one, here `suweiaitongmeng_4`. It has to be the key of another skin of the same ship, which has no main key itself |

## Features

These are not free text: each value stands for a tag the game defines on its skins, under a name of our own (the enum
`ShipSkinFeature`). A value that is not in this table makes the Api refuse the whole file, so a new tag in the game needs a
new member of that enum first, in a version of the suite that users then have to update to.

| Value | What it means |
|---|---|
| `Live2D` | A Live2D painting |
| `Background` | Comes with a background of its own |
| `Effect` | Special effects; no skin has this tag now |
| `DynamicBackground` | Comes with an animated background |
| `BackgroundMusic` | Comes with its own music |
| `Dynamic` | A Spine painting |
| `DynamicPlus` | A Spine painting with something more; what exactly is not confirmed |
| `DualForm` | Changes between two forms, each under a painting key of its own |
| `Live2DPlus` | Live2D with more scenes, all under one painting key |
| `DoubleVoice` | Two states of the skin, each under a painting key of its own; what else it adds is not confirmed |
| `Asmr` | An ASMR version of the skin, under a second painting key that usually ends in `_asmr` |
| `Light` | One skin has this tag now; what it does is not confirmed |

Only skins with `DualForm`, `DoubleVoice` or `Asmr` can have a `mainPaintingKey`.
