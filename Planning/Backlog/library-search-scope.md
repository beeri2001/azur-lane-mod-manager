# Library search: what it should search

- **Status:** Hint done (2026-09-25); what else to search is open
- **Origin:** user, 2026-09-25

## What

The search box used to say "Search ship or skin", but it searches the mod's name plus its ship/character
(`ModListItem.SearchText`), so for mods that have no ship (loading screens, login screens, other non-skin types) it only
matches the name. The hint now says "Search mods".

## Open points

What else should be searched: description, authors, category, file names?
