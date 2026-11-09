# Doc comments on the public methods that have a plain comment

- **Status:** To do
- **Origin:** user, 2026-11-09
- **Related:** [review-the-whole-project.md](review-the-whole-project.md)

## What

The solution describes a public, internal or protected method with a `///` doc comment, and a private method with a
`//` comment. A search on 2026-11-09 counted 739 non-private methods with a doc comment, and 22 non-private methods outside the tests with a `//` comment instead. Those become `///` doc comments (with
`<see cref>` and `<paramref>`, as `CLAUDE.md` says), unless the comment says why an override does what it does, which
can stay a `//` comment; that is decided per method.

The 22, as of 2026-11-09 (the line is the method's):

- Desktop app: `App.cs:36`, `Pages/Import/ImportPage.xaml.cs:25`, `Pages/Import/ImportReviewPage.xaml.cs:30`,
  `Pages/SettingsPage.xaml.cs:30`, `Startup/ShipCatalogLoading.cs:36`, `ViewModels/DesktopProgressTexts.cs:50`,
  `ViewModels/Import/ReviewedModItem.cs:271`, `ViewModels/Library/ModExportDialogViewModel.cs:359`
- Mobile app: `Pages/ModDetailsPage.xaml.cs:54`, `Pages/ModListPage.xaml.cs:48` and `:58`,
  `MobileApp.ModSync/ModSyncService.cs:504`, `MobileApp.ModSync/ModSyncStatus.cs:43`
- Shared: `Bundles/Paintings/UnityPaintingComposer.cs:234`, `Events/EventBus.cs:113`, `Mods.Data/ModCatalogStore.cs:207`,
  `Progress/ProgressGroup.cs:62`, `Progress/ProgressService.cs:78`, `Progress/ProgressStep.cs:33`,
  `Ui/Views/AspectRatioView.cs:43`, `Ui.Animations/PropertyTweener.cs:142` and `:145`

## Open points

- Some may be members of private nested types, where a `//` comment fits the private methods' way; check each.
- The tests' 130 or so public test methods with a `//` note above them stay as they are.
- Private methods keep their `//` comments; whether that should be written down in `CLAUDE.md` is the user's call.
