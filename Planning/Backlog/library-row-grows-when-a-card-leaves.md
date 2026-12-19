# The library's first row gets taller each time a card leaves the list

- **Status:** Open (bug): to be fixed right after the favourites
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

## To find out

- Why the list adds the 16 pixels. A first guess, not checked: the row's height is measured again with the spacing counted
  in, each time a card is removed.
- Whether a card that comes into the list does the same, whether portrait has it, and whether the desktop app's library
  has it.
