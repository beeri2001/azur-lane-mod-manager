# A split mod gets the preview named after its skin

- **Status:** Done (2026-11-06): see "Done"
- **Origin:** user, 2026-11-06, from a pack with one directory per ship that holds several skins and an image per skin
- **Related:** [import-needs-the-ship-list.md](import-needs-the-ship-list.md), [../importer.md](../importer.md)

## What

A directory that holds several skins (layout D, `MergedDumpRecognizer`) is split into a mod per skin, and none of them
got an image of the directory as its preview: the images were taken to show the whole dump, so each split mod got a
preview created from its bundles.

Some packs come with an image per skin, named after it, next to a small copy and a credit image of the creator:

| Split mod | Images in the directory |
|---|---|
| `Vicksburg` | `Vicksburg Default.png`, `Vicksburg Default_p.png` |
| `Vicksburg - Dazzling Diva of the Raceway` | `Vicksburg Dazzling Diva of the Raceway 1.png` and `2.png`, each with a `_p.png` |

The Raceway skin's two images show its two forms (`weikesibao_2` and `weikesibao_3`), which are one mod.

## Wanted

The split mods get their image as the preview, matched by name; nothing else in the plan changes (user, 2026-11-06):

1. Names are compared on their letters and digits only, ignoring case; the mods keep their names.
2. An image's name is compared with the split mods' names and keys, and with the names every skin of the game gets as a
   mod and their painting keys; the longest name it starts with decides (all the images above start with "Vicksburg",
   the Raceway images go to the Raceway mod). Many packs name the images after the painting keys instead ("u31.png",
   "u31_2.png", "kewei_idol.png"). An image of a skin whose bundles are not there goes to none, also when its name has
   no "Default".
3. Only "Default", a number and a "p" (of a small copy) may follow that name, each optional. Packs also name images
   after words of their own: in the real collections "Chi_AnSpring.png", "HomuraSummer.png" and
   "ConstellationBunny.png" show another skin than the default one, so an image with any other word goes to none. Tried
   and dropped: allowing any word, which gave all five such images to the wrong mod.
4. Among the images of one mod, the preview is chosen as for a mod directory (`ModDirectoryReader.ChoosePreview`, the
   largest file). The mod keeps its other images, such as the small copies, as its unused files, at their names, so
   they are not lost; they are still listed as left out, as in a mod directory (user, 2026-11-06). The images that match
   no mod, such as a credit image of the creator, stay only left out.
5. When several split mods have the same name, their images go to none of them. The game has no two distinct skins of
   one ship with the same name: a skin's second form has its name too, and is part of that skin's mod.
6. A mod without a matching image gets a preview created from its bundles, as before.

The split mods keep needing a review, so a wrong match is seen there.
Names only match when the split mods are named after their ship and skin, which needs the ship list.

## Done

- `SplitModImageMatcher` (`Readers/`) matches the images, with the names of the game's skins from
  `BundleGrouper.GetSkinModNames` and their painting keys; `MergedDumpRecognizer` gives each split mod its preview,
  keeps its other images with it, and reports the images as before.
- Tests: `SplitModPreviewTests`, with Vicksburg and its real skin names in `TestShips`.
- Checked on four real collections against the plans from before: apart from the previews and the kept images, every
  mod is the same, and the issues that went are exactly the images that became previews.

## Open points

- Choosing a preview by hand in the review, from the images of the mod's directory: the images named after a word of
  the pack's own ("Spring", "Bunny") match no mod, so this is where they could still be used.
