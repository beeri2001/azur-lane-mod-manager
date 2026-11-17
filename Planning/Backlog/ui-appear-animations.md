# Animations for UI elements appearing on screen

- **Status:** Idea; the status chip on the mod cards fades in since 2026-11-17 (a first try that scaled it in was taken out again on 2026-10-13); other elements open
- **Origin:** user, 2026-10-13 ("When the 'status' chip is displayed on the cards in the mod-library, animate a scale animation from 0 to 1, so they animate in nicely"); user, 2026-09-27 ("animations for UI objects that appear on screen (cards / certain chips / etc)... can an item be itself responsible for the animation it does, so the CollectionView it is a part of doesn't need to know about it, kind of like how tweens in Unity can be hooked to OnEnabled()")
- **Related:** [small-mobile-ui-touches.md](small-mobile-ui-touches.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [xaml-style-regions-and-templates.md](xaml-style-regions-and-templates.md)

## What

Mod cards, status chips and similar elements should animate in when they first appear (in a `CollectionView`, a popup, or
anywhere else), without the container that holds them needing to know or trigger it.

## Wanted first: the status chip on the mod cards (user, 2026-10-13)

When the status chip is displayed on a card in the mod library ("Not installed", "Installed", "Installing" and so
on), it scales in from nothing to its own size, so the chips animate in nicely when the library opens.

**Scrolling through the open library must not play it again** (user, 2026-10-13).

### Tried on 2026-10-13 and taken out again

The chip became its own view (`ModStatusChipView`) that scaled in from its code-behind, 200 ms with an ease that grows
a little past the size and settles (`Easing.SpringOut`). Three things went wrong, in this order:

1. **The animation was mostly not seen.** It started on the chip's `Loaded`, which comes while the library page still
   slides in, or while the card is still below the screen's edge, so it was over before the user could see it.
2. **Opening the library got slower.** Each chip made a `PropertyTweener` to follow `IsStatusVisible`; that compiles
   an expression per card. Fine for the progress window's few entries, not for a list of cards. A plain tween per chip
   is cheap; one tween cannot drive several views, since a `Tween` belongs to one view.
3. **The fix for the first was not good.** A short wait before the tween made it visible, but would also play on every
   card that scrolls into view. Limiting it to "while the page opens" needed the page to announce its opening and a
   time window in which new chips animate; the user: "That does not feel like a good solution, let's scrap the
   animations for now."

### What a next try needs

- A real signal for "this card is now shown to the user as part of the page opening", not a timer: the page's
  transition has ended, the cards are laid out, and the card is one of the first ones.
- No per-card set-up that costs time when the list is built.
- Nothing on cards that scroll into view.

### Done on 2026-11-17: a fade-in when the library's check reaches the mod

The user asked for a fade-in to start with. The signal is one the library already had: when it opens, its quiet check
of the installed mods hides every chip and brings each one back as soon as that mod is checked. That comes after the
page opened and is seen by the user, so the chips appear a few at a time as the check goes through the library (it takes several mods at once).

- The chip is its own view (`ModStatusChipView`, mobile app). When it goes from hidden to shown it fades from nothing
  to full in 250 ms (`AppAnimations.ChipFade`). Two plain tweens per chip, made once, no `PropertyTweener`.
- A card reused for another mod while scrolling shows its chip at once: MAUI applies the new mod's bindings before the
  view hears that its binding context changed, and at that point the chip jumps to full, replacing a fade the binding
  may just have started. So only the same mod's chip coming back fades in.
- The check does not wait for the animations: each chip fades on its own, and several fade together when the check is
  quick.
- With Azur Lane not installed there is no check, and the chips show at once.

Checked on MuMu by the user (2026-11-17).

## How it is done

An element that animates is a small view of its own (XAML and code-behind) that starts a tween
(`Shared/AzurLaneModManager.Ui.Animations`) from its code-behind: on `Loaded`, the closest MAUI has to Unity's
`OnEnable`, or through a `PropertyTweener` on its view model. The list or page that holds it knows nothing about it.

Not a `Behavior` attached in XAML (user, 2026-10-13: "we decided to not use behaviours / xaml for tweens"). This item
suggested one before the animation project existed; that suggestion is withdrawn.

## Things to check

- Whether `CollectionView`'s view recycling on Android replays `Loaded` for a recycled cell the way it does for a newly
  created one. Not settled by the 2026-10-13 try.
- Keep it short and subtle; the goal is polish, not a slow reveal.
