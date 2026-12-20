# The library's first row gets taller each time a card leaves the list

- **Status:** Done (2026-12-20): the space between the cards is part of the card itself, so every row keeps its height
- **Origin:** user, 2026-12-19 (Android app on MuMu, in landscape)
- **Related:** [two-column-library-bug.md](two-column-library-bug.md), [mod-card-size-setting.md](mod-card-size-setting.md)

## What

In the Android app's library with a filter on, such as "Not installed", the cards of the first row get empty space under
their text. Every card is meant to have the same height: a square preview and a text area of a fixed height (72).

## How to see it

1. Open the library and choose "Not installed" under State, with more than one row of cards left.
2. Install a mod that overlaps no installed mod, by tapping its card. The card leaves the list.
3. The first row is now 16 pixels taller on MuMu (about 7 units). Every further install adds 16 more.

Choosing another filter and then "Not installed" again gives the right height back. Scrolling does not.

## What is known

- The 16 pixels are half of the space between two rows (`VerticalItemSpacing="14"`), at MuMu's 360 dpi.
- Only the first row kept growing in the test. In the user's screenshot the second row was slightly too tall as well.
- It is older than the favourites: with the heart taken out of the card the row grew just the same.
- Opening the library, changing the filter, scrolling, and adding or removing a favourite do not cause it.

## Why

- MAUI's Android list gives each card its part of the spacing by the card's position, and a card that is being removed has
  no position any more, so it gets none.
- That card is then measured 32 pixels wider than the others, and with its square preview 32 pixels taller. The list
  stretches the other cards of the row to the same height, less their own 16 pixels of vertical spacing, and they keep it.
- So it started with the square previews (2026-10-13): until then a card had a fixed height.

## The fix

The list has no item spacing; the card's template has the same space as the padding of a grid around the card. Moving only
the vertical spacing was not enough: the row then grew once, by the 32 pixels.

## Checked

- MuMu, landscape, with searches that take one or two cards away at a time, and bring them back: the second row stayed at
  the same place every time. Before the fix it moved down 16 pixels with each removal. The cards are where they were.
- Portrait was not tried: the cause and the fix are the same there.
- The desktop app has another list (WinUI's), without this spacing code. It was not tried there.
