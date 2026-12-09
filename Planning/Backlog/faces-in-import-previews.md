# Faces in the import's previews

- **Status:** Done (2026-12-09)
- **Origin:** user, 2026-12-01, testing the import from Android: the preview of "U-2501 - Treasure Behind the Water
  Curtain" shows the character without a face
- **Related:** [../importer.md](../importer.md), [bundle-contents-research.md](bundle-contents-research.md),
  [find-mods-already-in-the-game.md](find-mods-already-in-the-game.md)

## What

The game lays a skin's face over its painting while it shows it. The painting's layout file (`painting/<key>`) has a
named piece `face`, with a position and a size; the faces are a bundle of their own (`paintingface/<key>`), one
picture per expression, named by number. A character layer whose face is not drawn in shows no face without it.

What the layouts of modded skins that come with their face bundle hold (2026-12-09):

- In most, the `face` piece is switched off and has no picture: the painting has its face drawn in, and the game only
  lays the changing expressions over it. Their previews are right.
- In the others, the `face` piece is shown and points at the face bundle's expression "0". The preview
  (`BundlePreviewCreator`) draws it like any other layer when the face bundle is among the mod's files, from the mod's
  own layout and from the game's layout sent from Android alike (checked with the game's own files for U-2501's skin).
- In some of them the shown piece points at another bundle than the mod's face bundle, by its Unity file's name: the
  modded face bundle was rebuilt under a name of its own. Their previews leave the piece out: faceless where the
  painting has no face drawn in, and without the expression the game lays over it where it has one.

The expressions start at "1" in most face bundles and at "0" in the rest; each face picture is the size of the
layout's `face` piece. The first expression is not always a neutral face (surprised, pouting or blushing on about
half of the skins checked).

## Done

- When a layout's `face` piece is shown but its picture is not among the mod's files, and the mod brings the face
  bundle of the same name (`paintingface/<key>` for `painting/<key>`), the preview lays that bundle's lowest-numbered
  expression into the piece, stretched over its rect (user, 2026-12-09: the lowest number, also where it is not a
  neutral face, and also over a painting with its face drawn in, as the game draws a shown piece too). A layout
  without background (`_n`) takes the skin's face bundle, as the game has none of its own for it; a censored one
  (`_hx`) its own when the mod brings it. The face alone does not make a painting: a layout of which the mod brings
  none of the other layers is passed over as before.
- A switched-off `face` piece stays out, as the game leaves it until it lays an expression over a painting that has
  its face already.
- A mod without the layout file gets no face: the face's place is only in the layout. The game's own layout, which
  the phone sends with modded game files, counts as the layout.
- A mod without a `paintingface` bundle stays as it is.
- `UnityPaintingReader` takes the face bundle for its three painting methods; `BundlePreviewCreator` finds it among the
  mod's files for each layout it tries.
