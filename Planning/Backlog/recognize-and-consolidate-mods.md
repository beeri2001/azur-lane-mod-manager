# Recognize and consolidate mods of the same skin

- **Status:** Idea
- **Origin:** user, 2026-09-25
- **Related:** [api.md](../api.md) (import formats), [domain-model.md](../domain-model.md) ("Ships"),
  [ships-reference-data.md](ships-reference-data.md)

## What

Mods from different packs stay separate at import, for example the Amagi skin's live2d mod and its painting/shipyard-icon
mod.

Later: recognize that mods belong to the same skin, and consolidate mods when a pack is not grouped per ship/skin.

## Notes

Needs the ships and their skins as reference data (see the epic "Ship/skin reference catalog" in
[../use-cases-and-epics.md](../use-cases-and-epics.md)), because the recognition would match the skins named by a mod's
files.
