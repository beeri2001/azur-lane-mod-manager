# XAML style: regions and top-level data templates

- **Status:** To do; apply going forward, sweep existing pages later
- **Origin:** user, 2026-09-27
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md), [feedback-csharp-syntax-style.md](feedback-csharp-syntax-style.md)

## What

Two style preferences for MAUI XAML pages, to make them easier for a human to read:

1. **Group related controls with `#region`/`#endregion` comments**, the same way C# code is grouped. This includes the
   contents of a `CollectionView`, `Grid`, or other container with several children: a region around a logical group (for
   example "the filter bar", "the state chooser popup") rather than one long unbroken tree.
2. **`DataTemplate`s go at the top of the page, as page resources**, not defined inline inside the `CollectionView` (or other
   control) that uses them. XAML supports this: a `DataTemplate` can be given an `x:Key` in `ContentPage.Resources` and
   referenced from the control with `{StaticResource ...}`. This makes a template easy to find instead of buried inside the
   control tree.

## Where this applies now

`ModListPage.xaml` has an inline `DataTemplate` for `ModListItem` inside its `CollectionView`, and another for `FilterChip`
inside the chooser popup's `CollectionView`; neither file uses regions yet. `SettingsPage.xaml` has an inline `DataTemplate`
for `FilterChip` too.

## Note

Apply this to new or heavily-touched XAML from now on; do not restyle a page that isn't otherwise being changed, unless asked.
