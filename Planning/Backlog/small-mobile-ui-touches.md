# Small touches to the mod library and the mod details page

- **Status:** Done (2026-11-17); the first two on 2026-10-13, the status chip's fade-in on 2026-11-17
- **Origin:** user, 2026-10-13
- **Related:** [ui-appear-animations.md](ui-appear-animations.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

Three small changes the user wanted done in one go.

## Done (2026-10-13)

### The "i" button on the cards is easier to hit

The round details button looks as large as before (32 across), but a see-through area around it takes the tap: 4
more on every side. A miss lands on the card, which installs or uninstalls the mod. A first version added 14 to the
left and below, which was too much on the small card size (user: "It's really just a couple pixels of extra room,
maybe 3 or 4").

### The game file paths on the details page can be selected

A long press on a path in the files list selects text, with Android's own Copy, Share and Select all. The app does not
handle the copying.

- `SelectableLabel` (a `Label` of its own type) and one line at start-up that allows selection for that type; a plain
  MAUI `Label` cannot be selected.
- **A long path is no longer shortened: it wraps onto a second line.** Android does not shorten text that can be
  selected (with both set, the path wrapped anyway and its second line was cut off). So what the user asked for, the
  whole path when copying a shortened one, holds because nothing is shortened.

Checked on MuMu in landscape: a tap just outside the "i" circle opens the details; a long press on a path selects it
and shows Copy, Share and Select all; a long path wraps. On the phone the user tried an earlier build of the same day.

## Done (2026-11-17): the status chip on the cards fades in

A scale-in was tried on 2026-10-13 and taken out again the same day (user: "That does not feel like a good solution,
let's scrap the animations for now"). The fade-in that replaced it, and what went wrong with the first try, are in
[ui-appear-animations.md](ui-appear-animations.md).
