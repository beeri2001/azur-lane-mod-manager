# Backlog

Smaller work items, ideas, open bugs and reminders, one file per item. The larger initiatives are the epics in
[../use-cases-and-epics.md](../use-cases-and-epics.md); this directory is for the pieces that are not an epic of their own.

Each file has the same layout: a title, a short header (status, origin, related items), then what it is about, what has
been done, and the open points. When an item is finished, set its status to Done and keep the file, so the decisions stay
findable. New items go here as a new file, plus a line in the tables below.

## Open

| Item | Status |
|---|---|
| [Show the library's storage in maintenance, and warn when it runs full](library-storage-in-maintenance.md) | Open: the placeholder card is gone from the home page (2026-11-14); what the mod server reports and when it warns is to be decided |
| [Review every text shown in the app](review-all-texts.md) | In progress: rules set and applied to every text (2026-11-09); each screen still to be checked in the apps |
| [The ship list lags behind the game](ship-list-lags-behind-the-game.md) | Open: a new ship's skin gets no ship or is taken for a story painting; the import review says to leave it out and import it again once the list has the ship |
| [Replace the CollectionViews](replace-collection-views.md) | Open: each of the three lists needed a workaround (empty view, screen-reader names, Android sizing); what replaces them is not decided |
| [Small touches to the mod library and the mod details page](small-mobile-ui-touches.md) | Two of three done (2026-10-13): the "i" button has a larger tap area, the game file paths on the details page can be selected (and wrap, no longer shortened); the status chip's animation is put off |
| [Test the Api on the Raspberry Pi (Linux)](pi-linux-test.md) | Waiting for the user, with a reminder |
| [A root README for users](readme-for-users.md) | Written (2026-11-14): the README for users with screenshots, and the getting-started guide; the download waits for the first release |
| [Survey Azur Lane's AssetBundles directories](assetbundles-directory-survey.md) | Survey done (2026-10-16, MuMu): 118 directories, 58,241 files, 29.2 GB; one key per skin across the skin directories, only `loadingbg` rotates; what to build from it is not decided |
| [Azur Lane's own hash manifest files (hashes*.csv)](game-hash-manifest-files.md) | Researched (2026-10-16): MD5, one list per download group, they name exactly the game's files and show the ones that are not its own; not used by the apps yet |
| [Support or detect other Azur Lane clients (JP, CN, ...)](other-azur-lane-clients.md) | Idea, not planned; depends on demand |
| [Animations for UI elements appearing on screen](ui-appear-animations.md) | Idea; a first try for the mod cards' status chip was taken out again (2026-10-13): not seen, slower opening, no good trigger. Animations are tweens from a view's code-behind, not behaviours in XAML |
| [Staggered loading of the mod cards](staggered-card-loading.md) | Only if needed |
| [Move to .NET 11](dotnet-11.md) | Open |
| [A mobile-app wrapper class around Mod](mobile-mod-wrapper-class.md) | Later, when a fourth per-mod value would become another parameter |
| [Mod groups and group installing](mod-groups.md) | Idea, after installing individual mods works |
| [Recognize and consolidate mods of the same skin](recognize-and-consolidate-mods.md) | Idea |
| [Mod detection via file ownership](mod-detection-via-file-ownership.md) | Idea |
| [Phone storage limits and sync optimization](phone-storage-limits.md) | Deferred |
| [Auth/pairing between devices](auth-and-pairing.md) | Deferred |
| [Sync availability when the Api's host PC is off](sync-when-the-api-host-is-off.md) | Deferred |
| [Multi-device MobileApp support](multi-device-mobile-app.md) | Deferred |

## Done

| Item | Status |
|---|---|
| [Review the whole project](review-the-whole-project.md) | Done (2026-11-09): unused code (2026-11-07), methods only the tests used moved to spies in the tests; every workaround stays (user), and no service serves only a rare case |
| [Problems found importing real downloaded mods](importer-real-world-problems.md) | Done (2026-11-09): a fresh import through the desktop app (2026-11-07) led to three naming changes the same day (a default skin's mod is named "<ship> - Default", a mod directory packed with its pictures is named after the outer one, mods named after their ship alone get their skin's name when it would clash); every collection planned as one drop (2026-11-09) found variants with other names, now read as variants; mods a drop holds twice stay for the user to leave out |
| [Small touches to the desktop app's mod details page](mod-details-page-touches.md) | Done (2026-11-09): one-line file rows are as high as their text, and a button by the files opens the mod's directory in Explorer when the mod server runs on this PC; the mobile app's details page needs neither; a mod server on another machine is an idea for later |
| [Doc comments on the public methods that have a plain comment](doc-comments-on-public-methods.md) | Done (2026-11-09): 13 of the 22 got a `///` doc comment; 6 belong to private nested types and 3 overrides only say why they run, so those keep `//` |
| [A cancellation token instead of the details page's show counter](details-page-cancellation-token.md) | Done (2026-11-09): showing another mod cancels the requests still running for the earlier one; leaving the page cancels nothing. The same for the import review (taken names, re-import, created pictures), the details page's preview and the update check |
| [Cancel the import while it reads what was chosen](cancel-reading-an-import.md) | Done (2026-11-07): a Cancel beside the reading stops it, and the start shows again |
| [Dropping several directories or files on the import page imports them all](import-several-dropped-items.md) | Done (2026-11-07): everything dropped, or several files chosen, is read into one review |
| ["Azur Lane is running" while only a background process of it exists](game-running-check-background-process.md) | Done (2026-11-07): a game process without activities (started by Android in the background) no longer counts as running; checked on MuMu and a Samsung phone (Android 16), whose dump needed a reader fix |
| [Tell the apps about mod changes the way the ship list's are told](announce-mod-changes-like-resources.md) | Not planned (2026-11-07): the sync button brings the mod server's changes |
| [The import does not plan without the ship list](import-needs-the-ship-list.md) | Done (2026-11-06) |
| [The apps read the ships again when the mod server's ship list changes](apps-follow-the-mod-servers-ship-list.md) | Done (2026-11-06): a versions route for the fetchable resources, checked only when needed |
| [A split mod gets the preview named after its skin](split-mod-previews-from-image-names.md) | Done (2026-11-06) |
| [The import review's source directory card goes to the bottom](import-review-source-card-at-the-bottom.md) | Done (2026-11-06) |
| [A failed revert of an edit hides why the edit failed](failed-edit-revert-hides-cause.md) | Done (2026-11-06): the catalog's failure is kept and the failed revert logged; no repair |
| [Keep the phone's install state when its catalog's schema changes](keep-install-state-across-schema-changes.md) | Done (2026-11-06): the catalog (Api and phone) and the desktop app's failed uploads are migrated with EF Core migrations, so the install state survives an update; a file of the last version before them is adopted |
| [Fetched resources and older versions of the suite](fetched-resources-and-older-versions.md) | Done (2026-11-06): a format number with tolerant reading, a too-new outcome the apps show, updating recommended in orange and skipping a version removed |
| [Skip a newer version](skip-newer-version.md) | Removed (2026-11-06): the "Skip this version" switch of 2026-10-28 is gone, as updating is now recommended |
| [An icon for the apps and the tray program](app-icon.md) | Done (2026-10-28): "AL" over "MM" in IBM Plex Mono, in the accent blue on white; one SVG pair for both apps' `MauiIcon`, and an `.ico` with every size for the tray program |
| [A table of Azur Lane's ships](ships-reference-data.md) | Done (2026-10-28): 693 ships and their 2,092 skins (retrofits are skins) as data of our own in `FetchableResources/`, which the Api fetches from the public repository into its own ship catalog and serves on `GET /ships`; both apps get the ships (the phone keeps a copy), and mods refer to them by id; the desktop app chooses them (2026-10-27); the Api can fetch them once the repository is public |
| [A mod's type, subcategory and tags overlap](mod-type-subcategory-and-tags-overlap.md) | Done (2026-10-28): type and animation always follow from the files (the own format included, and the details page's animation when files change), the importer adds no tags, and the "Choose…" problems are gone |
| [Split by type as a step of its own in the importer](importer-split-by-type-step.md) | Done (2026-10-28): `BundlePlacer` became `InvalidGameFileFilter`, `MixedTypeModSplitter` and `OrphanPreviewReporter`, run in that order after the recognizers; no change in behaviour |
| [Determine a mod's ship from its files](determine-ship-from-files.md) | Done (2026-10-27): a mod stores its ships' ids, a skin gets its ship from its bundles, and a skin without exactly one ship cannot be imported or saved; the apps show the ships' names; the desktop app's review and details page choose the ships with a search box and chips |
| [A mod's type follows its bundles](mod-type-follows-its-bundles.md) | Done (2026-10-27): the type follows from the files and is only shown, one type per mod (the importer splits, the details page refuses), the game directories per type, the details page finds a skin's ship |
| [Create a preview from the bundles for a mod that has none](previews-from-bundles.md) | Done (2026-10-23): the import review creates one for each mod without one, from the whole painting (put together from its prefab and `_tex` bundles), else a layer, the dock card or the background |
| [Tell a file's game file from what is inside the bundle](game-file-from-bundle-contents.md) | Done (2026-10-22): a file goes to the game path its bundle names, on the details page and in the import (which also splits dumps by the bundles' own names and leaves unusable files out, for the user's approval) |
| [What is inside Azur Lane's bundles](bundle-contents-research.md) | Researched and prototyped (2026-10-22): a bundle names its own game path and its dependencies; mods keep the game path, and either the rest of the identity (edited in place) or none of it (rebuilt); read through AssetsTools.NET (decided) |
| [Show "Installed - outdated" for a mod that changed after its install](installed-outdated-state.md) | Done (2026-10-22): the install state keeps the files it wrote (catalog schema 7); a mod whose files changed since shows "Installed - outdated", and installing it again updates it |
| [Continue an unfinished upload where it stopped](continue-unfinished-uploads.md) | Done 2026-10-21 (step 7.8 of the desktop app): a failed mod keeps its draft, and its next upload sends the current details and only the files that did not arrive or changed since |
| [Check that a game file is a Unity bundle](game-file-signature-check.md) | Done (2026-10-21): `UnityBundleSignatureChecker` reads a file's first bytes; the details page and the importer read the bundle itself since 2026-10-22 |
| [Update check](update-check.md) | Done (2026-10-21): the Api reads the latest GitHub release (`GET /latest-version`, cached), the apps say when a newer version is available and link to it; updating itself is still open |
| [Version match check (apps and Api)](version-match-check.md) | Done (2026-10-21): an app only uses an Api built from its own commit (`GET /version`); otherwise its card says "Version mismatch" |
| [Infer how a skin is animated when "Skin" is chosen](infer-skin-animation-on-category-change.md) | Done (2026-10-21, step 7.7 of the desktop app): `SkinAnimationClassifier`, the importer's rule, fills it in from the files in the import review and on the details page; replaced 2026-10-27, the animation is no longer chosen ([mod-type-follows-its-bundles.md](mod-type-follows-its-bundles.md)) |
| [The back button in the desktop window's title bar](desktop-title-bar-back-button.md) | Done (2026-10-21, step 7.6 of the desktop app): Windows' own arrow is hidden (the toolbar's `BackButtonVisible` mapping); every pushed page brings its own way back |
| [A black line along the desktop window's edges](desktop-window-edge-line.md) | Done (2026-10-21, step 7.5 of the desktop app), kept as it is: Windows 10's own one-pixel window border, which an app cannot change there |
| [The desktop app's screens lag when they open](desktop-screens-lag-when-opened.md) | Done (2026-10-21, step 7.4 of the desktop app): measured; only a screen's first open lags, most of all Import's, from EF Core's first use of the failed uploads' database, which is now prepared when the app starts |
| [Export and import mods in our own format](export-and-import-own-format.md) | Done 2026-10-20 (step 6 of the desktop app): `mod-metadata.almm.json` in the mod's root (game files, preview, the catalog's details, the preview's placement), written and checked by `ModMetadataFileWriter`/`Reader`, the export of the library's selected mods (`ModExportService` and its dialog), and the import of it (`MetadataFileRecognizer`); the round trip tried on an emptied mod server; decided and built 2026-10-28: a mod keeps the files of its directory that the import does not install, as unused files (a checkbox per mod in the review, listed, added and removed on the details page), and the export writes them into `unused` and lists them, so an import gives them back |
| [Paste a mod's preview from the clipboard](paste-preview-from-clipboard.md) | Done (2026-10-20, step 7.3 of the desktop app): "Paste clipboard" on the details page's preview card, enabled while the clipboard holds a picture or an image file; a pasted picture is a PNG in the app's cache until its edit is done |
| [Fixes and a larger zoom for the preview editor](preview-editor-fixes.md) | Done (2026-10-20, step 7.2 of the desktop app): the wheel zooms either tab, a zoom of up to 5, Reset back to the saved placement, and the zoomed images no longer take the clicks over the tabs |
| [The desktop library says when the mod server is not connected](library-says-when-not-connected.md) | Done (2026-10-20, step 7.1 of the desktop app): the `CollectionView`'s `EmptyView` was never drawn on Windows; the page shows its texts itself, and when not connected a heading, a line and "Search again" |
| [Image display settings for the previews](preview-image-display-settings.md) | Done (2026-10-20, step 5 of the desktop app): a square card frame with a centre and zoom per mod and a zoom for the details page, set in the desktop app's preview editor; a small card image made from the crop, which both apps' cards show; open: where the placement is stored |
| [Import and remove through the Api (retire the command-line commands)](import-and-remove-through-the-api.md) | Done: the Api side (2026-09-26, editing 2026-10-16), the test commands in `AzurLaneModManager.Api.PrototypingApp` (2026-10-06), and the desktop app imports (2026-10-18), edits and deletes (2026-10-19) through it |
| [Importer: recognize formats by itself, and import mixed directories](importer-format-detection.md) | Done: `ImportPlanner` (2026-10-04), used by the test import (2026-10-06) and the desktop app's import (2026-10-18), and the suite's own format (2026-10-20) |
| [Go through the solution for design rule mistakes](design-rule-review.md) | Done (2026-10-17): three utilities now instance services, switch lookups as dictionaries, a naming rule in `CLAUDE.md` with the names made consistent; what stays static and why is in the item |
| [Credit the third-party work the apps use](credit-third-party-licences.md) | Done (2026-10-16 phone, 2026-10-17 desktop): a credits screen in each app (Settings > About > Credits), with the works that app uses, and `Docs/Credits/`; the NuGet packages not for now |
| [Microsoft.Data.Sqlite's pool can hand one connection to two callers](flaky-catalog-concurrency-test.md) | Done (2026-10-16): updated to 10.0.13, which fixes upstream bug [dotnet/efcore#39008](https://github.com/dotnet/efcore/issues/39008); 30 full test runs without a failure |
| [Show what a job is working on in the progress window](progress-step-details.md) | Done (2026-10-15): a line under each job's bar says what it works on right now (facts per step from the progress service) |
| [Handle "the game's files cannot be reached" in one place](central-shizuku-unavailable-handling.md) | Done (2026-10-15): one handler for every command opens the Shizuku form; when the library's check cannot reach the game's files, every card says "Unknown - Shizuku unavailable" |
| [Show the preview images without popping in](preload-preview-images.md) | Done (2026-10-15): the mod details page fades its preview in when it is loaded, instead of it popping in; the library's cards wait for a small card image from the preview editor |
| [Update MAUI from 10.0.20 (the mod library's scrolling stops by itself)](update-maui-to-10-0-90.md) | Done (2026-10-15): 10.0.110 in all six projects; the scrolling is fixed on the phone; a Debug build needs its old `bin/Debug` and `obj/Debug` deleted once |
| [Main form / general UI redesign](main-form-ui-redesign.md) | Done (2026-10-13): home page with status cards, a floating progress window, per-orientation layouts, and the mod details page in the mobile app; the preview position editor (desktop app, done 2026-10-20) and the text review are items of their own |
| [Redesign when the Shizuku form opens](shizuku-form-opening-redesign.md) | Done (2026-10-13): not at startup, only for a Shizuku action, its status card or the settings |
| [Setting for the mod card size](mod-card-size-setting.md) | Done (2026-10-13): Small / Medium / Large in the settings screen, cards keep a square preview (3:4 made the cards too upright) |
| [The import should take the full-size image as the preview](import-full-size-preview.md) | Done (2026-10-13): the largest image file is the preview, whatever its name; fast enough on MuMu and the phone without resizing (2026-10-15) |
| [One place that reads and writes the apps' settings](single-settings-store.md) | Done (2026-10-13): `ISettingsStore` in its own project `AzurLaneModManager.Settings`, with the settings in one list (`Setting`); the theme, the card size and the server address go through it |
| [Take Prototyping out of the mobile app](prototyping-out-of-the-app.md) | Done (2026-10-13): the whole `AzurLaneModManager.MobileApp.Prototyping` project is deleted (the debug page, the debug services, the old game file scanner), and the redesign's temporary test job with it |
| [The mod library's header and filters take too much height](library-header-height.md) | Done (2026-10-13): a less tall search box and filters, the count inside the search box, one row in landscape, a less tall navigation bar in landscape; the filter popup scrolls and its dimming reaches the screen's edges |
| [Central progress service](central-progress-service.md) | Done: built 2026-10-07, planned steps in groups, its own project `AzurLaneModManager.Progress`; the sync, installs and the check report to it, shown in the floating progress window of both apps (phone 2026-10-13, desktop 2026-10-18) |
| [Layout follow-ups after the repository clean-up](layout-follow-ups.md) | Done (2026-10-08): UI texts into the MobileApp, stale-directory answers into ApiContract, one `MainThreadGuard` fewer, solution folders like the directories, Copilot file removed; Prototyping in the app is its own item |
| [Clean up the repository root](clean-up-the-repository-root.md) | Done (2026-10-08): all code in `AzurLaneModManager/`, shared projects in `Shared/`, Core split into Mods, Mods.Data, AzurLaneFiles, Events and ApiContract, the tests grouped like the code |
| [Automated tests in the repository](automated-tests.md) | Done (2026-10-07): shared libraries, Api, importer, `ModInstaller` and the sync covered; the device runs stay scripts |
| [The sync stores a mod with an invalid file path before it notices](sync-checks-the-answer-first.md) | Decided (2026-10-07): stays as it is, nothing is written outside the mod library; look again at the first release |
| [Explicit, grouped values for every enum](explicit-enum-values.md) | Done (2026-10-07): renumbered from 10 in groups; the stored `ModInstallStatus` kept 0 to 5, made explicit |
| [Doc comments: references instead of code markup](doc-comment-style.md) | Done (2026-10-07): every `<c>` replaced by a `cref`, a quoted literal or plain words; seven broken crefs fixed |
| [The catalog's `Default Timeout=5` shortens SQLite's retries](sqlite-default-timeout-shortens-retries.md) | Done (2026-10-06): the keyword is removed, back to the library's 30-second retries; comment corrected |
| [ModInstaller: conflicts taken before the gates](modinstaller-conflict-race.md) | Fixed (2026-10-06): conflicts looked up again under the gates; found by the tests |
| [The DesktopApp targets Android instead of the desktop](desktop-app-target-platform.md) | Done (2026-10-06): MAUI on Windows only, sharing the theme and services through `AzurLaneModManager.Ui` |
| [Updating a mod that gained a file fails](upsert-mod-new-file-bug.md) | Fixed (2026-09-30): the new file is added through the context; found by the tests |
| [Tests for the Api's draft endpoints](api-draft-tests.md) | Done (2026-09-30): 37 tests in `Tests/AzurLaneModManager.Api.Tests` ([task plan](../Tasks/tests-api.md)) |
| [Group the MobileApp's Services, or split into projects](mobile-services-structure.md) | Done (2026-09-29): split into `ApiIntegration`, `ModSync`, `ModInstall` projects |
| [Don't show exception messages directly in the UI](exception-messages-shown-in-ui.md) | Done (2026-09-27): `ModInstallException` split into typed exceptions carrying facts, display text mapped in a new shared `ExceptionMessages` |
| [Install and uninstall mods on the phone](install-mods-on-the-phone.md) | Done (2026-09-26/27, `5340d68`): install/uninstall, conflict handling, per-mod locking, the WAL fix, a real-bundle test on MuMu |
| [Don't write or delete mod files while Azur Lane is running](dont-write-while-game-running.md) | Done (2026-09-27): `ModInstaller` refuses to install/uninstall while the game is running, checked via Shizuku (`pidof`) |
| [Validate that Azur Lane is installed](validate-azur-lane-is-installed.md) | Done (2026-09-27): `RequiresAzurLaneInstalledException` guards `ModInstaller`/`GameLauncher`, mod cards fade and stop reacting to taps while the game is not installed |
| [Exceptions belong in the exception tag of a doc comment](exceptions-in-doc-comments.md) | Done (2026-09-27): three comments fixed, nothing else found in a repo-wide sweep |
| [XAML style: regions and top-level data templates](xaml-style-regions-and-templates.md) | Done (2026-09-27): every page swept, at both the page level and inside dense templates |
| [Empty library during a long first sync](empty-library-during-first-sync.md) | Decided (2026-09-26): stays as it is; the floating progress window of the UI redesign shows the sync's progress |
| [The discovery scan only tries the default port](discovery-port-limit.md) | Reviewed (2026-09-26); accepted limitation (dialog hint added), UDP beacon if it ever matters |
| [Delete dangling files when a mod is removed](delete-dangling-files-on-remove.md) | Done (2026-09-26): files first, plus the `/stale-directories` endpoints |
| [Button on the home screen to open Azur Lane](open-azur-lane-button.md) | Done (2026-09-26) |
| [Expression-bodied members for single-line methods](expression-bodied-single-line-methods.md) | Done (2026-09-26) |
| [Library search: what it should search](library-search-scope.md) | Done (2026-09-26): broad search over all the mod's texts |
| [Move the importing into its own project](importing-into-own-project.md) | Done (2026-09-26): `AzurLaneModManager.Importing` holds the formats; the Api keeps `ModImporter` |
| [Resolve all compiler warnings and IDE suggestions](compiler-warnings-and-ide-suggestions.md) | Done (2026-09-26): 227 IDE suggestions triaged, 0 left; rules recorded in `.editorconfig` |
| [Start the discovery's fallback scan sooner](faster-discovery-fallback-scan.md) | Done (2026-09-26): the gateway is asked at once; mDNS on the phone answers within a fraction of a second; the 3 s delay could be shorter |
| [The library sometimes shows two wide columns on the emulator](two-column-library-bug.md) | Fixed (2026-09-26): the span is set before the list is attached |
| [Keep the scroll position when the library reloads](keep-scroll-position-on-reload.md) | Done (2026-09-26): the list updates in place |
| [Reload the mod library when a sync finishes](reload-library-after-sync.md) | Done (2026-09-25) |
| [Move UI actions from code-behind handlers to view-model commands (MVVM)](mvvm-ui-actions-to-commands.md) | Done for the mobile app (2026-09-25); the debug page is left out on purpose |
