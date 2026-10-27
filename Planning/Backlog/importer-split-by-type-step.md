# Split by type as a step of its own in the importer

- **Status:** Idea (2026-10-27), no priority
- **Origin:** user, 2026-10-27, while building [mod-type-follows-its-bundles.md](mod-type-follows-its-bundles.md)
- **Related:** [mod-type-follows-its-bundles.md](mod-type-follows-its-bundles.md), [../importer.md](../importer.md)

## What

The importer splits a mod whose files are of more than one type (`ModCategoryClassifier`) into one mod per type. That
split is in `BundlePlacer`, the internal pass `ImportPlanner` runs after the recognizers, next to the checks that leave
out unusable, duplicate and unsupported files. It was put there because every layout passes through it, so one place
covers them all.

The placer's name does not say what it does, and the split is conceptually the recognizers' kind of work (which files
belong together as one mod, as the merged dump's split by base name is), not validation.

## The idea

Two steps instead of one, in this order in `ImportPlanner.Plan`:

1. Recognizers, as now.
2. **A split by type** (new, a class named for what it does): one mod per type of the files, the skin keeping the name
   and the preview, the others named with their type added (`ManualReviewReason.SplitByType`). Metadata-file mods are
   skipped, as now. It needs every file's game directory, which a usable bundle has since the bundles are read first.
3. **The validation**, what `BundlePlacer` does besides the split: leave out files that are not usable bundles, the
   second of two files naming one game path and files no type claims, and drop mods left without files. It gets a name
   that says so (`ModFileValidator` was suggested).
4. The ships, as now.

## Open

- Whether a file no type claims is better left out by the split (it cannot be put in a type) or by the validation.
- The names: the user found `BundlePlacer`, and the first candidates for its new name, ambiguous.
