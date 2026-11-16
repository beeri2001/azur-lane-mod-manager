# Move to .NET 11

- **Status:** Done (2026-11-16)
- **Origin:** user, 2026-11-14
- **Related:** [flaky-catalog-concurrency-test.md](flaky-catalog-concurrency-test.md),
  [../desktop-app.md](../desktop-app.md) (Windows workarounds)

## What

The solution targeted .NET 10: plain `net10.0` for the shared projects and the Api, `net10.0-android` for the Android
app, `net10.0-windows10.0.19041.0` for the desktop app, and `net10.0-windows` for the tray.
Move it to .NET 11, with the packages that go with it (MAUI, EF Core and `Microsoft.Data.Sqlite`, ASP.NET Core).

## Decided

- Move now (user, 2026-11-14): .NET 11 is supported too, and the move to .NET 12 follows about half a year after .NET 12
  comes out.
- The library's grid works with MAUI 11's new handler instead of going back to the old one (user, 2026-11-16, after a
  prototype): the page gives WinUI's grid the card width itself. Designing the cards' layout again would not avoid that:
  any grid whose cards follow their column's width needs it.
- Keep the app's Windows workarounds in one list, checked after every MAUI update (user, 2026-11-16):
  [../desktop-app.md](../desktop-app.md), "Windows workarounds".

## Done (2026-11-16)

- Every project targets `net11.0` (`-android`, `-windows`); MAUI is 11.0.10, the other Microsoft packages 11.0.0, and
  the `dotnet-ef` tool 11.0.0.
- AppStorage's `Microsoft.Extensions.Configuration.Abstractions` reference is gone: .NET 11 includes it, and NuGet's
  NU1510 failed the build.
- CsWinRT1032 failed the build wherever a collection expression was given to an interface type (`IReadOnlyList<T>`,
  `IEnumerable<T>`) in a project that targets Windows: 5 places in `Ui` and 9 in the desktop app. Each now creates an
  array (`new T[] { ... }`), or puts a spread into a local of a concrete type first.
- The shared MAUI projects' Android minimum went from 21 to 24, the lowest .NET 11 builds for; the Android app itself
  already needs 32.
- The Android app targets API 37 (Android 17), the version .NET 11 builds against; with 36 the build warned
  (`XA1006`, `XA4211`).
- On Windows, MAUI 11 shows a `CollectionView` with a new handler (`CollectionViewHandler2`, on WinUI's `ItemsView`):
  - WinUI's grid takes every card's width from the first card, which asks for the whole width, so the library had one
    column. `ModLibraryPage` now gives the grid the card width itself (`MinItemWidth`), the way MAUI's handler does
    for a `CollectionView` with a `WidthRequest`.
  - `MouseDragScroller` and `ListItemNamer` were hooked on the old handler's mapper, so on MAUI 11 they no longer ran.
    The drag scroller is hooked on the new handler. `ListItemNamer` and `INamedListItem` are gone: MAUI 11 names a
    list item after its view's `SemanticProperties.Description`, which the library's cards and the review's rows bind
    to the mod's name.
  - MAUI 11 draws a `CollectionView`'s `EmptyView`, so the library's and the review's texts for an empty list are their
    lists' `EmptyView` again, instead of a view laid over the list (`HasNoCards` and `HasNoShownMods` are gone).
- No new EF Core migrations: both migrated databases match their last migration. EF Core 11 warns that the SQLite table
  rebuild in `RemoveModTags` cannot run in a transaction; that migration is committed, so it stays as it is.

Tested in the Windows Sandbox: the library's grid at two window widths, after switching sections and after a mod's
details; a control run without `MinItemWidth` had one column again. The cards are read by their names (UI Automation),
the empty search and the not connected texts show, and "Search again" works from the empty list.
Dragging the library's list with the mouse scrolls it, without selecting or opening the card it started on.
The review's rows are read by the mods' names, and its empty list shows "No matching mods".
A publish over the .NET 10 publish broke the mod server's database routes until it was published again from empty; see
[release-structure.md](release-structure.md).

Tested on MuMu (API 37 target): the app starts, Shizuku is ready, the library's grid shows its cards, and the app found
a mod server running on .NET 11 and synced its library.

## Not done

- The desktop app's sections still slide in again when the user comes back to one after a page change in it: MAUI 11
  does not change that ([desktop-section-slides-in-again.md](desktop-section-slides-in-again.md)).
