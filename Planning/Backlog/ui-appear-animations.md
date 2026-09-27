# Animations for UI elements appearing on screen

- **Status:** Idea
- **Origin:** user, 2026-09-27 ("animations for UI objects that appear on screen (cards / certain chips / etc)... can an item be itself responsible for the animation it does, so the CollectionView it is a part of doesn't need to know about it, kind of like how tweens in Unity can be hooked to OnEnabled()")
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md), [xaml-style-regions-and-templates.md](xaml-style-regions-and-templates.md)

## What

Mod cards, status chips and similar elements should animate in when they first appear (in a `CollectionView`, a popup, or
anywhere else), without the container that holds them needing to know or trigger it.

## How MAUI supports this

`VisualElement` has a `Loaded` event, fired once the element is attached to the visual tree and ready — the closest
equivalent to Unity's `OnEnable`. A reusable `Behavior<VisualElement>` (or a small base class/attached property) that plays a
fade/scale-in on `Loaded` could be attached to a card's root `Border` (or the chip's) in its `DataTemplate`, so the animation
lives with the element itself. The `CollectionView` (or any other container) stays unaware — it never starts or coordinates
anything.

## Things to check when this is built

- Whether `CollectionView`'s view recycling on Android replays `Loaded` for a recycled cell the way it does for a newly
  created one (it should, since recycling still reattaches the view, but this needs a device check — recycling is also what
  is suspected to cause the "card flicker" investigated the same day, see the install feature's test notes).
- Keep it short and subtle; the goal is polish, not a slow reveal.
