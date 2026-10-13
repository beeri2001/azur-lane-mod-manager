# Small touches to the mod library and the mod details page

- **Status:** To do, together (user, 2026-10-13)
- **Origin:** user, 2026-10-13
- **Related:** [ui-appear-animations.md](ui-appear-animations.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

Three small changes the user wants done in one go.

### 1. The status chip on the cards animates in

When the status chip is displayed on a card in the mod library, it scales from 0 to 1. Written out in
[ui-appear-animations.md](ui-appear-animations.md), with what still has to be worked out.

### 2. The "i" button on the cards is easier to hit

The round details button in a card's top-right corner (`ModCardTemplate` in `ModListPage.xaml`, 32 across) stays as
large as it looks now, but the area that reacts to a tap gets a bit larger, so it is harder to miss. A miss today lands
on the card, which installs or uninstalls the mod.

- One way: a see-through area around the button that carries the tap, with the visible circle inside it.

### 3. The game file paths on the details page can be selected

The paths in the files list of the mod details page (`ModDetailsInfoView`) should be selectable, so they can be
copied.

- When a path is shown shortened, copying should give the whole path, if that is possible.
- The app does not handle the copying itself (user: "dont handle copying yourself, I hope Android picks this up
  correctly"): it is left to Android's own text selection.
- To find out: what Android copies from a text that is shown cut off with "...", and whether a MAUI `Label` can be
  made selectable at all or the list needs another control for it.
