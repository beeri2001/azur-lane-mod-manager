# A split mod gets the preview named after its skin

- **Status:** Open
- **Origin:** user, 2026-11-06, from a pack with one directory per ship that holds several skins and an image per skin
- **Related:** [import-needs-the-ship-list.md](import-needs-the-ship-list.md), [../importer.md](../importer.md)

## What

A directory that holds several skins (layout D, `MergedDumpRecognizer`) is split into a mod per skin, and none of them
gets an image of the directory as its preview: the images are taken to show the whole dump, so each split mod gets a
preview created from its bundles.

Some packs come with an image per skin, named after it, next to a small copy and a credit image of the creator:

| Split mod | Images in the directory |
|---|---|
| `Vicksburg` | `Vicksburg Default.png`, `Vicksburg Default_p.png` |
| `Vicksburg - Dazzling Diva of the Raceway` | `Vicksburg Dazzling Diva of the Raceway 1.png` and `2.png`, each with a `_p.png` |

## Wanted

The split mods get their image as the preview, matched by name:

1. Names are compared on their letters and digits only, ignoring case.
2. An image belongs to the split mod whose name its own name starts with; when several fit, the longest name wins (all
   the images above start with "Vicksburg", the Raceway images go to the Raceway mod).
3. Among the images of one mod, the preview is chosen as for a mod directory (`ModDirectoryReader.ChoosePreview`, the
   largest file); the others stay ignored images, as do the images that match no mod.
4. A mod without a matching image gets a preview created from its bundles, as now.

The split mods keep needing a review, so a wrong match is seen there.
Names only match when the split mods are named after their ship and skin, which needs the ship list.

## Open points

- Choosing a preview by hand in the review, from the images of the mod's directory: only if the name matching turns
  out not to be enough.
