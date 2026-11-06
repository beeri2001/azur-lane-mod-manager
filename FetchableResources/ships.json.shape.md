# The shape of `ships.json`

The game's ships and their skins, as the Api reads them (`ShipDataReader`). The Api refuses the whole file when it breaks
anything below, and keeps the copy it has. It ignores a field it does not know.

## The file

| Field | Type | Required | What it is |
|---|---|---|---|
| `version` | text | Yes | The date and time the data was built, kept as long as the data does not change. The Api takes in a file only when this differs from what it holds |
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
| `hasSpineOffset` | true or false | No | Whether the game lists a placement for a Spine painting of this skin; missing means false. See "Spine paintings" |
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
| `Dynamic` | A Spine painting, on a skin the game sells; see "Spine paintings" for the other skins |
| `DynamicPlus` | A Spine painting with touch interaction; some `Dynamic` skins have that too, so what sets it apart is not confirmed |
| `DualForm` | Changes between two forms, each under a painting key of its own |
| `Live2DPlus` | Live2D with more scenes, all under one painting key |
| `DoubleVoice` | Two states of the skin, each under a painting key of its own; what else it adds is not confirmed |
| `Asmr` | An ASMR version of the skin, under a second painting key that usually ends in `_asmr` |
| `Light` | A control on the home screen changes the painting's lighting and particle effects; one skin has this tag now |

Only skins with `DualForm`, `DoubleVoice` or `Asmr` can have a `mainPaintingKey`.

## Spine paintings

A Spine painting works the same on every kind of skin: the files `spinepainting/<paintingKey>` and
`spinepainting/<paintingKey>_res`, sometimes with more parts. Only how the game labels it differs. The game only gives these
tags to skins it sells: a default or retrofit skin has no `features` at all, also when it has a Spine painting, as the default
skins of the highest rarity do. For those skins, `hasSpineOffset` is the sign of one.

This describes the game's own skin, not a mod of it. A mod's type comes from its own files: a mod with only the static
painting of a skin with a Spine painting is a static mod, and the game keeps playing its own Spine painting where it shows one.

It is a sign, not proof, because it only says the game lists a placement for one. Compared with the game's files on
2026-11-05:

| Skins with `hasSpineOffset` | How many | With a Spine painting in the game |
|---|---|---|
| Default | 51 | 47; not the 4 below the highest rarity |
| Retrofit | 6 | 6 |
| Other skins with the `Dynamic` feature | 168 | 168 |
| Other skins without it | 12 | 0 |

No default or retrofit skin without `hasSpineOffset` has a Spine painting in the game, and none has a Live2D painting.
