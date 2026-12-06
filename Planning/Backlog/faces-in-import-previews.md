# Faces in the import's previews

- **Status:** Open (2026-12-01)
- **Origin:** user, 2026-12-01, testing the import from Android: the preview of "U-2501 - Treasure Behind the Water
  Curtain" shows the character without a face
- **Related:** [../importer.md](../importer.md), [bundle-contents-research.md](bundle-contents-research.md),
  [find-mods-already-in-the-game.md](find-mods-already-in-the-game.md)

## What

The game lays a skin's face over its painting while it shows it. The painting's layout file (`painting/<key>`) has a
named piece `face`, with a position and a size; the faces are a bundle of their own (`paintingface/<key>`), one
picture per expression. A character layer whose face is not drawn in shows no face without it.

The preview the importer creates from a mod's bundles (`BundlePreviewCreator`) puts the layers together that the
layout names, but leaves the `face` piece out, so such a painting comes out faceless.

## Proposal

- When a mod brings the layout file and the skin's `paintingface` bundle, the preview lays the face over the painting,
  at the place and size of the layout's `face` piece.
- It takes the first expression in the `paintingface` bundle (user, 2026-12-01).
- A mod without the layout file gets no face: the face's place is only in the layout. That is so for most modded game
  files sent from Android, whose layout file stays the game's own; their preview shows one layer, the character's
  first (user, 2026-12-01: that is fine).
- A mod without a `paintingface` bundle, or with a face drawn into the painting, stays as it is.

## Open points

- Whether the first expression is a neutral face on most skins; check a few before building it.
- How the piece's place and the face picture's size match up (scaled to the piece, or at the picture's own size).
