# A mod's type, subcategory and tags overlap

- **Status:** Done (2026-10-28)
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

## Found while looking (2026-10-28)

- The details page never works out a skin's animation again when its files change: adding a `live2d` bundle to a
  static skin leaves the chip at "Static", which nothing on the page can fix any more.
- A mod in the suite's own format still takes its type, animation and tags from its metadata file, not from its files:
  the one way left for a type to contradict the files.
- The tags add nothing to search (which already looks in the subcategory) or the library filters (which use the
  subcategory).

## Decisions (user, 2026-10-28)

- **Type and animation always follow from the files.** Both stay stored fields, because the cards, the filters, the
  phone, the Api and the ship rule read them, but they are worked out again whenever the files change: on the details
  page when files are added or removed, and in the importer for every layout, the suite's own format included (its
  metadata file no longer decides them, and its files are left out or split by type like any other mod's).
- **No automatic tags.** The importer stops adding `live2d` and `dynamic`; tags are only the user's own words. Mods
  that already have them keep them (no release yet), and the user can remove them on the details page.
- **The type and animation problems go.** With both worked out from the files they cannot happen any more:
  `ModMetadataValidator` checks only the name (and the ships), and the category and subcategory members of
  `ModMetadataProblem` and `ModReviewProblem` go with their "Choose…" texts. The Api's own check that a mod has a
  category stays as the last guard.

## Done (2026-10-28)

- **Importer:** `ModCategoryRules.GetTags` is gone, so a proposed mod has no tags but a metadata file's. A mod in the
  suite's own format goes through `BundlePlacer` like any other: a listed file no type claims is left out
  (`ImportIssueReason.UnsupportedKind`), files of different types are split, and `ProposedMod.PlaceFiles` works out its
  category and subcategory from the files.
- **Details page:** `EditedModDetails.ClassifyAnimation` works out a skin's subcategory from the files it will have
  (`SkinAnimationClassifier`; a refused file counts for nothing, any other mod gets none); the page calls it after files
  are added or removed, and the animation chip follows.
- **Problems:** `ModMetadataValidator.FindProblems` takes only the name; `ModMetadataProblem` and `ModReviewProblem` lost
  their category and subcategory members, and `DisplayableText` the "Choose…" texts.
