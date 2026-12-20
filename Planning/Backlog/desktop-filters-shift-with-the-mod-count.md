# The desktop library's filters shift to the right when a filter is applied

- **Status:** Open
- **Origin:** user, 2026-12-19

## What

The number of mods stands at the right end of the desktop library's search box. When a filter or a search is applied it
changes from "11 mods" to "3 of 11 mods". The search box gets wider for the longer text, and the filter buttons next to it
move to the right.

The search box should keep its width, and the text should grow to the left, into the search box, as in the Android app.

## Why (read in the code, not tried yet)

In `ModLibraryPage.xaml` the grid with the search box and the filters is only as wide as its content
(`HorizontalOptions="Start"`), so the search box's `*` column follows the width of what is in it, including the count. In the
Android app the grid has the width of the page, so its search box does not follow the text.

## To keep in mind

- The search box still has to get narrower first in a small window, and no wider than now in a large one.
- A filter button also gets wider or narrower with the value chosen in it. That is not part of this item, but the search box
  should not change with it.
- Changing the number of favourites, as in "9" to "10", should not change the search box either.
