# Go through the solution for design rule mistakes

- **Status:** Done (2026-10-17)
- **Origin:** 2026-10-16, when a static address parser was written for the desktop app's connection to the mod server
  and the user set the rule that utilities are instance services
- **Related:** the rules in `CLAUDE.md` ("C# style")

## What

Go through every project for code that breaks a design rule, starting with the one that started this item: **utilities
are instance services** (a class with instance methods, registered and passed in through the constructor), not static
classes. Static classes stay for constants (such as `ApiDiscovery`, `AppIdentity`, `AppPalette`, the texts) and for
the nested `Factory` classes.

On 2026-10-16 the solution had 34 static classes outside the tests. Each one is either constants (fine), a `Factory`
(fine), extension methods (to decide case by case: whether they are a convenience on a type, or a utility in disguise),
or a utility to turn into a service.

**Duplicate code between the apps** (user, 2026-10-16: "Do the mobile app & desktop app reuse everything that they
can & should reuse?"): look for code that exists twice (in the mobile app and the desktop app, in the Api and an app, or
in two test projects) and move what both need into the shared project of its feature. What depends on the platform
(Android's service discovery, the phone's subnet scan, the desktop's start of the shipped Api) stays per app.

While going through the code, also look for the other design rules in `CLAUDE.md` that a build does not check, such as:

- services that report UI text or display decisions instead of facts;
- "only one at a time" logic that does not use one `TryEnter`-style primitive;
- fixed lookups written as switch helper methods instead of dictionary or set fields;
- method names or comments that say which thread they run on.

## Done

- 2026-10-16, with the desktop app's connection to the mod server (user: consolidate what has to do with the current
  changes now): what both apps' searches for the Api share moved out of the phone's discovery into the new
  `AzurLaneModManager.ApiSearch`, as instance services: reading a typed address (`ApiAddressParser`), asking an address
  whether it is the Api (`ApiIdentityChecker`), the saved address (`SavedApiAddress`) and the state of a search
  (`ApiSearchState`). The tests' `InMemorySettingsStore` moved into `Tests.Support`.
- 2026-10-17, with the desktop settings: the startup entry, the theme choices and the credits moved into shared
  projects instead of being copied.
- 2026-10-17, the review itself (user: "Do a refactor before continuing, such as static classes that should be
  services, conventions, structure", "only refactor if it makes sense", "keep service / class naming policies
  consistent across the solution"):
  - **Now instance services:** `ModSearch` (the phone's library, and the desktop library next), `AndroidProcessDumpReader` (was the
    static `AndroidProcessDump`, passed to the Shizuku process checker) and `DesktopAppLocator` (was the static
    `DesktopAppLocation`, which reads the disk, as its counterpart `ShippedApiLauncher` does).
  - **Fixed lookups as dictionaries** instead of switch helpers: the colour of a Shizuku state and of a mod list status,
    the card's activity text, a skin subtype's colour, and a preview's content type and extension.
  - **Names:** a naming rule in `CLAUDE.md` (a type's name says its role; an implementation is named by what it runs on,
    as a prefix). Renamed: `AzurLaneFileReader_Shizuku`, `AzurLaneFileWriter_Shizuku` and
    `AzurLaneGameProcessChecker_Shizuku` to `ShizukuAzurLaneFileReader` and so on; the phone's `ApiDiscoveryService` to
    `MobileApiDiscovery` (as the desktop's `DesktopApiDiscovery`); the importer's `BundleNameUtility`, `ModNameUtility`
    and `ModCategoryUtility` to `...Rules`; the phone's `LocalModStorageService` to `LocalModStorage` (as the Api's
    `ModLibraryStorage`).
  - **Conventions:** the one `var` and the one primary constructor (`MainApplication`) left; `Mods.Tests` used the
    namespace of an old project name.
  - **Thread names:** the local functions of `NavigationService` and `DialogService` were called
    `PushOnMainThreadAsync` and the like; now they say what they do (`PushViewModelPageAsync`, `ShowPromptAsync`).
  - Checked and nothing to change: no service uses the displayed texts, and every "one at a time" place has a single
    primitive (the per-mod gates of `ModInstaller`, the sync's and the library's serial locks).
- 2026-11-05, with the whole-project review: `ModDirectoryLayout`, kept static until then, was split. Its fixed names
  (preview, card image, `.edit` and `unused` directories) are the constants of `ModDirectoryNames`, which the request in
  `ApiContract` refers to; its rules are an instance service, registered in the Api and both apps, and created by
  `ImportPlanner` for the importer's parts as it creates its others.

## Kept static, and why

- **Constants and lookups of constants:** the texts, `AppPalette`, `AppColors`, `AppIcons`, `AppAnimations`,
  `ModConstants`, `AzurLaneFileConstants`, `ImportingConstants`, `AzurLaneGame`, `AzurLaneGamePaths`,
  `KnownGameDirectories`, `ApiDiscovery`, `AppIdentity`, `ThirdPartyCredits`, `ModInstallExceptionMessages`,
  `ModDirectoryNames`.
- **Entry points and framework conventions:** `Program`, `MauiProgram`, `ModEndpoints` (maps the endpoints),
  `ModCatalogServiceCollectionExtensions` (registration).
- **Conveniences on a type:** `SettingsStoreExtensions` (reading an enum setting), `SkinSubTypes` (an enum's stored
  text), `ShizukuStateExtensions` and `ModListStatusExtensions` (the label and colour of a state).
- **`ApiJson`:** the JSON settings the Api and its clients share.
- **`FirewallHelp`:** the text the Api's "firewall" command prints.
- **Internal helpers of one public service:** the importer's `ModNameRules` and `ModCategoryRules`
  (behind `ImportPlanner`), and `ShizukuListingParser` and `ShizukuCommandFailure` (behind the Shizuku reader and
  writer). Making them injectable would thread them through several classes for nothing.
- **`MainThreadGuard`, twice** (in `Ui` and in `ShizukuAccess`): five lines each; sharing one would make the Shizuku
  library depend on the shared MAUI views.
- **Test helpers:** `CatalogConnectionPool`, `SyncAssert`, `ImportPlanAssert`.

## Kept in a shared project, and why

- **The install state** (`ModInstallState`, `InstalledModFile`, `ModInstallStatus` in `Mods/Install`) is the phone's
  own, but it stays in the shared `Mods` project: `Mod.InstallState` and the shared `ModCatalogDbContext` map it, and a
  shared project cannot refer to a phone project's types. Moving it means a phone-only database of its own, which is
  the open item [keep-install-state-across-schema-changes.md](keep-install-state-across-schema-changes.md); the move
  goes with that item. Until then the Api's copy of the tables stays empty.
