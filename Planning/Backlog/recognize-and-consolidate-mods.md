# Recognize and consolidate mods of the same skin

- **Status:** Idea
- **Origin:** user, 2026-09-25
- **Related:** [api.md](../api.md) (import formats), [domain-model.md](../domain-model.md) (`SkinFileId`, character catalog)

## What

Mods from different packs stay separate at import, for example the Amagi skin's live2d mod and its painting/shipyard-icon
mod.

Later: recognize that mods belong to the same skin, and consolidate mods when a pack is not grouped per ship/skin.

## Notes

Needs the character/skin reference catalog to be filled (see the epic "Character/skin reference catalog" in
[../use-cases-and-epics.md](../use-cases-and-epics.md)), because the recognition would compare a mod's files with the skin's
known files.
