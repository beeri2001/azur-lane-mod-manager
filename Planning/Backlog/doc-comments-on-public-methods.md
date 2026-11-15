# Doc comments on the public methods that have a plain comment

- **Status:** Done (2026-11-09)
- **Origin:** user, 2026-11-09
- **Related:** [review-the-whole-project.md](review-the-whole-project.md)

## What

The solution describes a public, internal or protected method with a `///` doc comment, and a private method with a
`//` comment. A search on 2026-11-09 counted 739 non-private methods with a doc comment, and 22 non-private methods outside the tests with a `//` comment instead. Those become `///` doc comments (with
`<see cref>` and `<paramref>`, as `CLAUDE.md` says), unless the comment says why an override does what it does, which
can stay a `//` comment; that is decided per method.

The 22, as of 2026-11-09 (the line is the method's):

- Desktop app: `App.cs:36`, `Pages/Import/ImportPage.xaml.cs:25`, `Pages/Import/ImportReviewPage.xaml.cs:30`,
  `Pages/SettingsPage.xaml.cs:30`, `Startup/FetchAndLoadShipCatalog.cs:36`, `ViewModels/DesktopProgressTexts.cs:50`,
  `ViewModels/Import/ReviewedModItem.cs:271`, `ViewModels/Library/ModExportDialogViewModel.cs:359`
- Mobile app: `Pages/ModDetailsPage.xaml.cs:54`, `Pages/ModListPage.xaml.cs:48` and `:58`,
  `MobileApp.ModSync/ModSyncService.cs:504`, `MobileApp.ModSync/ModSyncStatus.cs:43`
- Shared: `Bundles/Paintings/UnityPaintingComposer.cs:234`, `Events/EventBus.cs:113`, `Mods.Data/ModCatalogStore.cs:207`,
  `Progress/Steps/ProgressGroup.cs:62`, `Progress/ProgressService.cs:78`, `Progress/Steps/ProgressStep.cs:33`,
  `Ui/Views/AspectRatioView.cs:43`, `Ui.Animations/PropertyTweener.cs:142` and `:145`

## Done (2026-11-09)

- **13 got a `///` doc comment:** `App.OnStart`, `ImportPage.OnAppearing`, `ImportReviewPage.OnAppearing`,
  `FetchAndLoadShipCatalog.RunAsync`, `DesktopProgressTexts.DescribeDetail`, the `ReviewedModItem` constructor (its summary
  names `leftOutFileKeepers` with `<paramref>`: a single `<param>` tag fails the build, CS1573, unless every parameter
  has one), the mobile `ModListPage.OnBackButtonPressed`, `ModSyncStatus.Factory.FilesFailed`, `ModCatalogStore.AddMod`,
  `ProgressGroup.CreateSnapshot`, `ProgressService.EndOperation`, `ProgressStep.CreateSnapshot` and
  `AspectRatioView.MeasureOverride`.
- **6 are members of private nested types** and keep their `//` comment, like other private code:
  `ModExportDialogViewModel.TreeDirectory.AddFile`, `ModSyncService.FileDownload.Factory.ForPreview`,
  `UnityPaintingComposer.Canvas.Blend`, `EventBus.Subscription.Deliver`, and `PropertyTweener.Registration.Run` and
  `Complete`.
- **3 overrides keep their `//` comment**, which only says why they run: the desktop `SettingsPage.OnAppearing`, and the
  mobile `ModDetailsPage.OnAppearing` and `ModListPage.OnAppearing`.

## Open points

- The tests' 130 or so public test methods with a `//` note above them stay as they are.
- Private methods keep their `//` comments; whether that should be written down in `CLAUDE.md` is the user's call.
