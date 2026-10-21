# Infer how a skin is animated when "Skin" is chosen

- **Status:** To do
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
