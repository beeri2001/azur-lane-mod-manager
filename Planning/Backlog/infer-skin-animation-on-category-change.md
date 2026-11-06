# Infer how a skin is animated when "Skin" is chosen

- **Status:** Done 2026-10-21 (step 7.7 of [../desktop-app.md](../desktop-app.md)); replaced 2026-10-27: the category
  and the animation are no longer chosen ([mod-type-follows-its-bundles.md](mod-type-follows-its-bundles.md)), so
  only the importer uses `SkinAnimationClassifier` now
- **Origin:** user, 2026-10-18, while testing the import review
- **Related:** [../importer.md](../importer.md), [../desktop-app.md](../desktop-app.md)

## What

In the import review, switching a mod's category to "Skin" leaves "How it is animated" empty, so the mod is invalid
("Choose how the skin is animated.") until the user picks static, dynamic or Live2D. The importer already knows how to
tell this from the mod's files when it proposes the mod (`ModCategoryRules.Classify`, from the game directories of its
files: `live2d` for Live2D, `spinepainting` for dynamic, else static).

Choosing "Skin" should fill in how it is animated the same way, from the mod's files, so the user only changes it when
the guess is wrong.

Decided (user, 2026-10-21): also on a mod's details page (step 4 of [../desktop-app.md](../desktop-app.md)), which
shares the metadata rules with the review: there the files are the mod's game paths on the mod server. Step 7.7 of
[../desktop-app.md](../desktop-app.md).

## Done

- The rule is in one place, `SkinAnimationClassifier` (in Mods): Live2D with a live2d bundle, dynamic with a
  spinepainting bundle, else static. The importer (`ModCategoryRules.Classify`) and both screens use it.
- The import review: choosing "Skin" again fills in how it is animated from the mod's files (`ReviewedModItem`).
- A mod's details page: a skin keeps the subcategory it had, or the one it has on the mod server; only a mod without
  one (a loading screen made a skin) gets it from its files' game directories (`ModDetailsViewModel`).
- Tried in the Windows Sandbox (recorded): a Live2D mod of the import review switched to "Loading screen" and back to
  "Skin" shows Live2D again and stays ready.
- Found then (user, 2026-10-21): the "How it is animated" row was hidden for the other kinds, so choosing one made the
  scrolled page shorter and moved it under the mouse; the next click landed elsewhere. On both screens the row now
  stays, dimmed and not clickable, for a loading or login screen (user's choice over keeping an empty gap).
