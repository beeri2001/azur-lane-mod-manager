# Library search: what it should search

- **Status:** Done (2026-09-26)
- **Origin:** user, 2026-09-25 ("what else should be searched?"), decision 2026-09-26: "broad, kind of like ElasticSearch does but without any weights"

## What

The search box used to look only at the mod's name plus its ship (`ModListItem.SearchText`), so mods without a ship (loading
screens, login screens, other non-skin types) matched on the name alone. The hint changed from "Search ship or skin" to
"Search mods" on 2026-09-25.

## Done

The search is broad and forgiving (`ModSearch` in `AzurLaneModManager.Core/Mods`):

- **What is searched:** one text per mod made of its name, ship, category, subcategory, description, authors, tags and the
  names of its files. Not searched: the preview, the source link and the ids (nobody types those).
- **How it matches:** the query is split into words and **every word must appear somewhere** in that text, as part of a word
  ("fall" finds "Fallen"). Case, accents and word order do not matter ("bunny amagi" finds the same as "amagi bunny"). An empty
  query matches everything.
- **No weights:** a mod either matches or it does not; the list keeps its order. (The word-by-word matching is like
  ElasticSearch, but with AND between words rather than OR: without a ranking, OR would return too much for a two-word
  search. Switching to OR would be a one-line change in `ModSearch.Matches`.)

Checked with a throwaway console test of `ModSearch` (23 checks) and on MuMu with the 5-mod test catalog.

## Ideas for later

- A hint that says what can be searched (part of the text review, [review-all-texts.md](review-all-texts.md)).
- Highlighting the matched words on the cards, or matching words that are only close (typos): not needed now.
