# A mod's type, subcategory and tags overlap

- **Status:** To do (2026-10-28), not started
- **Origin:** user, 2026-10-28, while building [mod-type-follows-its-bundles.md](mod-type-follows-its-bundles.md)
- **Related:** [mod-type-follows-its-bundles.md](mod-type-follows-its-bundles.md), [../importer.md](../importer.md),
  [../desktop-app.md](../desktop-app.md)

## What

Since a mod's type (category) and a skin's subcategory follow from its files and are only shown, they say much of what
the tags say:

- The importer adds the tags `live2d` and `dynamic` from the bundles (`ModCategoryRules.GetTags`), which is the skin's
  subcategory again: a dynamic skin shows the chip "Dynamic" and the tag "dynamic" side by side on its details page.
- The type, the subcategory and the tags are three fields for what the files already show.

Look at them together: what each is for (the library's filters, search, the cards, the user's own words), which of them
stay as stored fields and which can be worked out, and what the details page and the import review show of each.

## The problems that go with it

The metadata checks (`ModMetadataValidator`, `ModMetadataProblem`) still have a problem for a missing or unknown
category and subcategory, and their texts (`DisplayableText.Import`) still tell the user to choose ("Choose what kind of
mod it is."). Neither page can choose any more, so a mod whose stored type or subcategory is missing or wrong (hand-edited
Api data, for example) shows a problem the user cannot fix, and cannot be saved. Decide what those problems become: gone,
reworded, or a different way out (for example working the value out from the files when the page is opened).

## Open

- Whether the automatic tags stay, go, or become something other than a copy of the subcategory.
- Whether a skin's subcategory and the type stay stored fields or are worked out from the files when needed.
- What a mod with a type or subcategory the files do not give shows and can do.
