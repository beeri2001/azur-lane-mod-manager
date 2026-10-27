# A mod's type follows its bundles

- **Status:** To decide
- **Origin:** user, 2026-10-27, after the ship picker was built
- **Related:** [determine-ship-from-files.md](determine-ship-from-files.md), [../importer.md](../importer.md),
  [../desktop-app.md](../desktop-app.md)

## What

A mod's type (skin, loading screen, login screen) and a skin's subcategory can be chosen freely in the import review and
on the details page, while the importer already works them out from the bundles. That leaves three loose ends.

### Changing the type on the details page

Switching a mod to a skin on the details page (a loading screen, or a mod without bundles yet) leaves it without a ship,
or with the first ship it had. The ship is not found from its bundles there, as the importer does
(`SkinShipFinder`), and adding files to a skin without a ship does not look for one either; the user has to choose it.

### Bundles of more than one type in one mod

The importer makes a loading or login screen only when every file goes to the loading backgrounds directory; anything
else is a skin. A mod with a skin's bundles and a loading screen's bundle is one skin, with the loading screen as one of
its files: it installs both, and nothing points it out.

### Whether the type can be chosen at all

The bundles decide skin or screen, and how a skin is animated. Only login against loading screen cannot be told from them
(the importer guesses it from the name). A type chosen against the bundles gives a mod that contradicts its files.

## Thoughts so far (user, 2026-10-27)

- There is hardly a reason to change a mod's type, unless the import got it wrong, and it is not clear how that would
  happen.
- Undecided: check a changed type with the importer's rules, or not allow the type to change at all.
- Combining bundles of different types in one mod probably makes no sense: a mod may then only have bundles of its own
  type. Or a new mod type, a kind of "collection", holds bundles of several types.
- Working the type out from the files (with only login or loading screen left to choose) sounds right, as long as the
  point above is kept in mind: it is not clear that a mod should allow bundles that do not belong to its type, except
  perhaps a collection.

### More kinds than skins and screens

The game has far more bundle directories than the two kinds the suite knows (see
[assetbundles-directory-survey.md](assetbundles-directory-survey.md)). A skin alone spans several: `painting`,
`paintingface`, `live2d`, `spinepainting`, and the chibi (`char`), the dock card (`shipyardicon`), the skill image
(`herohrzicon`) and icons (`squareicon`, `qicon`), all named by the skin's key. Beyond skins there are, among many others,
backgrounds (`bg`, `commonbg`), music and sound (`cue`), the 3D dorm (`dorm3d*`), effects (`effect`) and maps
(`chapter`). Today the importer makes everything that is not all loading backgrounds a skin, so a music or background mod
would become a "skin" without a ship. A type is therefore a set of game directories, not one, and the decisions above
need a list of which directories belong to which type (and which types the suite supports at all).

## Open

- List which game directories make up each type, and which further types to support (backgrounds, music, ...).

- Decide whether the type can change, and how it is checked.
- Decide what a mod with bundles of several types is: refused, split, or a collection type.
- If the type follows the files on the details page: find a skin's ship from its bundles there too, when it has none.
