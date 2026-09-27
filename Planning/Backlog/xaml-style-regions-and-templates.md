# XAML style: regions and top-level data templates

- **Status:** Done (2026-09-27): every page swept; see [[feedback-xaml-regions-style]] for the how-to-apply memory
- **Origin:** user, 2026-09-27
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md), [feedback-csharp-syntax-style.md](feedback-csharp-syntax-style.md)

## What

Two style preferences for MAUI XAML pages, to make them easier for a human to read:

1. **Group related controls with `#region`/`#endregion` comments**, the same way C# code is grouped, and at more than one
   level: both the page's own top-level sections (for example "the filter bar", "the state chooser popup") AND, inside a
   `DataTemplate` or any other dense block, its own distinguishable pieces (for example a `Grid.Triggers` block, a status
   chip `Border`, a details-button `Border`, a text area). A region is worth adding wherever a human would otherwise have
   to read several lines to tell where one thing ends and the next begins - not one per single control, and not for a
   short, already-simple page.
2. **`DataTemplate`s go at the top of the page, as page resources**, not defined inline inside the `CollectionView` (or other
   control) that uses them. XAML supports this: a `DataTemplate` can be given an `x:Key` in `ContentPage.Resources` and
   referenced from the control with `{StaticResource ...}`. This makes a template easy to find instead of buried inside the
   control tree.

## Done (2026-09-27)

- `ModListPage.xaml`: `ModCardTemplate` and `FilterChooserOptionTemplate` moved to page resources; page-level regions
  (search/filter bar, mod list, filter chooser popup) plus, inside `ModCardTemplate` itself, regions for the preview/
  placeholder block (with its `Grid.Triggers`), the status chip, the details button, and the name/subtitle text area.
- `ModDetailsPage.xaml`: regions for name/status, problem/replace, metadata (built together with the page, see
  [install-mods-on-the-phone.md](install-mods-on-the-phone.md)).
- `SettingsPage.xaml`: its `FilterChip` `DataTemplate` moved to page resources (`ThemeChipTemplate`); one region around
  the theme picker (the page is small enough that one region is enough).
- `MainPage.xaml`: no template to move, but regions added (status chips, game, navigation) since it had grown into one
  long unbroken tree of buttons and chips.
- `ShizukuPage.xaml`: left alone - four short controls, nothing dense enough to need a region.

## Note

Apply this to new or heavily-touched XAML from now on; do not restyle a page that isn't otherwise being changed, unless asked.
