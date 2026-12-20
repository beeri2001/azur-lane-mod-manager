# The desktop library's filters shift to the right when a filter is applied

- **Status:** Done (2026-12-20): the search box has one width, and the count grows to the left inside it
- **Origin:** user, 2026-12-19

## What

The number of mods stands at the right end of the desktop library's search box. When a filter or a search is applied it
changes from "11 mods" to "3 of 11 mods". The search box gets wider for the longer text, and the filter buttons next to it
move to the right.

The search box should keep its width, and the text should grow to the left, into the search box, as in the Android app.

## Why

In `ModLibraryPage.xaml` the grid with the search box and the filters was only as wide as its content
(`HorizontalOptions="Start"`), so the search box's `*` column follows the width of what is in it, including the count. In the
Android app the grid has the width of the page, so its search box does not follow the text.

The text typed in the box counted too: a long one made the box about three times as wide, up to the window's edge.

## The fix

The search box is 360 wide, whatever is in it, and it is the only one that gives way when the filters need the room. At the
window's smallest width there are more than 100 left for longer names in the filters.

Checked in the sandbox, at the smallest and a larger window width: without a search, with "2 of 10 mods" and with a very
long search text, the box and the filters stayed in place.

## What was kept in mind

- The search box still has to get narrower first in a small window, and no wider than now in a large one.
- A filter button also gets wider or narrower with the value chosen in it. That is not part of this item, but the search box
  should not change with it.
- Changing the number of favourites, as in "9" to "10", should not change the search box either.
