# DesktopApp

## Role

Frontend for the mod catalog. Used to import, change and manage mods. Talks to the `Api`, which will
normally be running on the same machine. See [architecture-overview.md](architecture-overview.md).

It does not install mods: what is installed is the phone's own business (decided 2026-09-26, see
[domain-model.md](domain-model.md)), so the desktop app shows no install state.

## Current state

**Decided 2026-10-06 (user): MAUI, Windows only.** `AzurLaneModManager.DesktopApp` targets
`net11.0-windows10.0.19041.0` (MAUI on Windows needs the Windows SDK version in its target; that version is also the
lowest Windows it runs on, Windows 10 2004) and is unpackaged (`WindowsPackageType` `None`), so it runs straight from
its build output. It shares the theme, navigation and dialogs with the MobileApp through `AzurLaneModManager.Ui`, and
the MVVM building blocks through `AzurLaneModManager.Mvvm`.

**The window** (built 2026-10-16, step 1 of the build order): `ShellPage` is a `FlyoutPage` in split mode, with the
sidebar (`SidebarPage`) as a fixed 240-wide pane on the left (Windows' fold-away button and back button are hidden, in
`MauiProgram`) and the section it shows on the right. `SectionNavigator` switches between the sections (`DesktopSection`:
Home, Mod library, Import, Settings); each is a `NavigationPage` of its own, so a section keeps its pages while another
one shows, and choosing the section that shows already goes back to its first page. The shared `NavigationService`
pushes onto the section that shows, so the sidebar stays. Home (`HomePage`, `HomeViewModel`) has the design's layout:
three status cards (mod server, unfinished uploads, and since 2026-10-21 updates, whose
`UpdateCardViewModel` the settings show too; `StatusCardView` from `Ui`), the mod library tile,
the import action and maintenance; the mod server's card follows the connection (below), the unfinished uploads' card
counts the mod server's drafts (step 3, part 5). A fourth card, library storage, only ever said it would come in a
later version; it was taken off on 2026-11-14 (user: not needed at all times): the storage is in maintenance since
2026-11-15, and the mod server's card warns when its disk is almost full, see
[Backlog/library-storage-in-maintenance.md](Backlog/library-storage-in-maintenance.md). While files from Android wait on the
mod server to be imported (2026-11-30, [Backlog/find-mods-already-in-the-game.md](Backlog/find-mods-already-in-the-game.md)),
the import tile turns green and its hint says how many (`WaitingGameFilesViewModel`), and the import's start page says
how many and how large, with Import and Discard (which asks first). The list is read again when the mod server is
found, when the home page or the import's start shows (`DesktopSectionShown`) and when the window becomes active
(`AppWindowActivated`); both are events on the event bus that other view models can use too. Import downloads them (`GameFileImportService`, in
`DesktopApp.GameFileImport`) into a directory of their own under `GameFileImportsDirectory` (default
`game-file-imports` in the data directory) and opens the review of its AssetBundles directory. The reference files the
phone sent with them (the game's own layout files of modded paintings) go into the download's `References` directory,
beside it, so they are never imported; the review's previews use them (`GameFileImportService.FindReferenceDirectory`),
they are not counted as waiting, and they are deleted from the mod server with the files. When that review is
cancelled, the files stay waiting on the mod server (cancelling is not discarding, user, 2026-12-01); when its upload
ends, they are deleted from the mod server. The copy stays while a failed upload is
uploaded again from it, and goes after that (checked at start and when the failed uploads change). The library and the settings are below; the import (step 3 of "The order to build it in")
and editing, deleting and selecting mods (step 4) are described there. The window opens at 1280 by 800 and is at least 1100 by 640 (user,
2026-10-19; it was 960 by 600, where a mod's details were too cramped): the sidebar, the preview with the name, and the
details' fields at their smallest width still fit side by side. Since 2026-12-20 that is its size at the first start;
later it opens as the user left it
([Backlog/remember-window-size-and-position.md](Backlog/remember-window-size-and-position.md)).

**The projects** (2026-10-18), laid out as the phone's: `DesktopApp.ApiIntegration` finds the mod server and talks to it
(the discovery, the catalog's and the drafts' clients); a feature is a project of its own, as `MobileApp.ModSync` is,
here `DesktopApp.ModUpload` (the upload, the failed and the unfinished uploads, their events) and
`DesktopApp.ModEditing` (editing a mod already on the mod server) and `DesktopApp.ModExport` (exporting mods into
directories on this PC, since 2026-10-20); the upload's models are in
`DesktopApp.Uploads` and their database in `DesktopApp.Uploads.Data`, as the catalog's are in `Mods` and `Mods.Data`.
`DesktopApp.Windowing` (since 2026-12-20) holds where the window opens.
`DesktopApp.Tests.Support` holds what the desktop app's test projects share (a failed uploads' database per test).

**The connection to the mod server** (built 2026-10-16, step 1): `AzurLaneModManager.DesktopApp.ApiIntegration` (plain
`net11.0`, tested against small web servers of the tests' own). When the app starts, `DesktopApiDiscovery` tries the
address the user typed in last time, then this PC (`127.0.0.1`, the default port: Windows waits a while on each of
`localhost`'s two addresses when nothing listens), then the Apis that advertise themselves on the network for a few
seconds (`MulticastApiBrowser`, mDNS with the library the Api advertises with); an address only counts once it answered
like the Api. When no Api answers at all, `ShippedApiLauncher` starts the tray program from the `Api` directory next to the app
and the search waits up to 20 seconds for it (`ApiDiscoveryState.Starting`); without a tray program there, or when a
step fails, the search ends as not found. A new search, or a typed address (`UseAddressAsync`, checked and remembered;
the settings page that asks for it is the next part), overtakes a search that runs: that one stops reporting and does
not start the shipped Api. The sidebar's box and the home page's card are one and the same card
(`ModServerCardViewModel`): searching, starting, connected (with the address, or orange with "Mod server's disk almost
full: 3.2 GB free" or else the update check's notice: "Update available", or that the ship and skin lists can no longer
be updated) or not found;
clicking it searches again when it was not found, opens the settings scrolled to the Updates row when it is another
version (since 2026-11-17), opens Settings > Maintenance when the disk is
almost full (`SectionNavigator.ShowFirstPageAsync`, then the page on top), and otherwise opens the settings, which check
the connection (see "A mod server that went away" below). The mDNS
browser only takes answers for the Api's service type, and finds nothing when mDNS cannot be used. Since 2026-10-21
the Api that was found is only used when it was built from the app's own commit (`ApiBuildChecker`, `GET /version`);
otherwise the search ends as `ApiDiscoveryState.OtherVersion`, the card is red with "Version mismatch" (app and mod
server differ), and the library says so in place of "not connected". That Api is the search's `AnsweringApi` (not its
`Api`), which only the update check asks. An Api of another build is passed over, so an old
one on another device, or an old tray program still running, does not keep the app from finding its own; the shipped
Api is not started while any other answers, on this PC or on the network (since 2026-12-09; before, only one on this
PC kept it from starting), so an Api of another build shows as "Version mismatch" and gets updated instead of being
quietly replaced by the shipped one. Since 2026-12-20 the Api is asked again for its build and the latest release when
the home page or the settings open and when the window comes to the front (`VersionRecheckService`).

**The settings** (built 2026-10-17, the last part of step 1; `SettingsPage`, `SettingsViewModel`), as in the mockup,
in a column 640 wide on the left: the theme ("Follow Windows", light, dark); the mod server, with its status (the same
card as the sidebar's; since 2026-11-30 with a "Restart" button while it is connected, see below), its address (checked, remembered and used at once; the line shows the address
typed in, or that there is none; since 2026-11-16 typed in the row itself, see below) and "Start with Windows" (the same `Run` registry entry as the tray program's menu,
`WindowsStartupEntry`, read again whenever the page shows; without the tray program next to the app the switch is off and
greyed); and About > Credits (Lucide only), a page of its own with a back arrow, as Windows' own back button is hidden.
Library > Maintenance, the leftover directories in the mod server's library, came with step 8 (see "The order to build
it in"). The mockup's "stops when the app closes" no longer holds: the
Api keeps running. Checked in Windows Sandbox: every row, a refused address, the theme, and that all of it is kept after
a restart.
The Updates row also updates the app and its mod server (`DesktopUpdateViewModel`, `DesktopUpdateService`, 2026-11-18),
or only the mod server when that alone is outdated: see [Backlog/self-update.md](Backlog/self-update.md).

**Where the app keeps its data** (2026-10-18): every app's project sets `<Company>AzurLaneModManager</Company>` and its
own `<Product>` (`Api`, also for the tray program that runs it, `DesktopApp`, `MobileApp`). The Api and the desktop app
build their data directory the same way, with the shared `AzurLaneModManager.AppStorage` (`AppStorageSettings`):
`%LocalAppData%\<Company>\<Product>\Data` unless the `Storage` section's `DataDirectory` moves it, and each file there
has a setting of its own (the desktop app's `FailedUploadsDatabasePath`, for `failed-uploads.db`, and
`CreatedPreviewsDirectory`, for the `created-previews` the import review creates from bundles, `CardImagesDirectory`,
for the library cards' pictures in `card-images`, and `LogDirectory`, for
the error log's `logs`; names the Api's settings do not use). The error log has one file a day (`errors-<date>.log`)
with every failure the app reports, and the files of the days before the last two weeks are deleted at the start. It
also gets every exception nothing handled (WinUI's, the app domain's and an unobserved task's), written before the app
ends, so a crash leaves its cause behind (2026-11-07); a failure WinUI ends the app for inside its own code may still
leave only Windows' crash dump. When
an action the user started fails, a dialog titled with the action ("Saving the mod's details failed") says why, in the app's own words for the kinds of failure it knows (the mod
server not reached or refusing, a file in use or missing, access denied), and where the log is, and can open that
directory; it never shows the exception's own text. Failures of work the app does by itself are only logged. The desktop app reads its settings the way the Api does (`StorageLocations` in the app's
`Storage` directory, as the Api's is in its own): `appsettings.json` and the git-ignored `appsettings.Local.json` next
to the program, environment variables (`Storage__DataDirectory`) and `--key=value` arguments. The environment variables
are the Api's names, without a prefix: a `DataDirectory` set for the desktop app moves the Api's data too when the
desktop app starts the shipped Api, which inherits it. Their files have different names, and each database refuses a
file of another kind (see [domain-model.md](domain-model.md)), so one can never take the other's. MAUI puts its own files (the preferences, a cache, the fonts) into
`%LocalAppData%\<Company>\<package name>`, and an unpackaged app's package name is the assembly metadata
`Microsoft.Maui.ApplicationModel.AppInfo.PackageName` (or else its title), so the project sets that to its product: the
default `Data` is the directory `FileSystem.AppDataDirectory` gives, and the title (the file's description) stays. A
moved data directory moves only the app's own files. On Android the mobile app keeps its data in its private
files directory whatever its company and product say.

**The library, read only** (built 2026-10-17, step 2; `ModLibraryPage`, `ModLibraryViewModel`), as in the mockup: the
title with the Import button (it opens the Import section), the search with the number of mods in it, the type and
subtype filters, and a grid of cards with as many columns as fit cards of at least 180, the phone's medium cards (three
in the smallest window, four in the design's; at 140 the fixed-height text made the cards slimmer than the phone's). The cards, the search and the filters are the phone's (`ModCard`, `ModFilters` in `Ui`; see
"Styling"), without the install state; the preview is square in both apps (`ModCard.PreviewHeightPerWidth`), so a preview
position saved later looks the same everywhere. `ModCatalogClient` (in `ApiIntegration`, not through the system's proxy)
reads the catalog (`GET /mods`) each time the page shows and when the search for the mod server ends, keeping a card per
mod as the phone does; a card's picture (the card image, `GET /mods/{id}/card-image`, when the mod has one since
step 5, otherwise `GET /mods/{id}/preview`) is downloaded once per revision into `card-images` in the data directory
(setting `CardImagesDirectory`, `CardImageCache` in `ApiIntegration`) and shown from that file; a new card shows its
letter until the file is there. Pictures of older revisions and of mods no longer in the library are deleted after each
load. Shown straight from the mod server, a card whose view was built again (filtering, coming back from a mod)
downloaded its image again, and a download cut off left it empty (2026-11-15). While the mod server is looked for, the cards that show stay (or the library
says it is loading); not found, or a catalog that cannot be read, says so instead of "no mods", and the chosen filters
stay for the next load. A click on a card opens its details
(`ModDetailsPage`, `ModDetailsViewModel`), read only, laid out as the phone's details held sideways (the mockup's fixed
band was its look, not its layout): the whole preview on the left with the name and the summary over its bottom, which
fades into the page, and the ship, type, subtype, authors, description, source and game files in cards in the right
45%. Unlike the phone's, the page follows the theme (since 2026-12-08): white with light cards in the light theme, the
phone's dark page and cards in the dark theme. The preview is its own image, not the card's picture, since a card shows the
crop saved in the preview editor and the details the whole image with a zoom of its own. As on the phone, the image is
as tall as the page in a frame as wide as its shape makes that, within a band of the page's width: here from the left
edge, coming out of the sidebar with a short fade from the sidebar's colour, to two thirds of the page, where the
phone's band ends; an upright image shows whole, a wide one fills the band and loses its sides, and a wider window
shows more. The view model loads the image and reads its shape, and the image fades in once loaded, as the phone's. Selecting
several mods, editing and deleting came with step 4 (see "The order to build it in"). Checked in Windows Sandbox on a test catalog of six mods (two with a
preview): the grid at 960 and 1240 wide, the filters, the search, a card shown again after a search, the details and
back. Windows' own back arrow in the title bar, which showed while a page was pushed, is hidden since step 7.6: every
pushed page brings its own way back.

What both apps' searches share is in `AzurLaneModManager.ApiSearch` (2026-10-16): reading a typed address
(`ApiAddressParser`), asking an address whether it is the Api (`ApiIdentityChecker`, not through the system's proxy),
the saved address (`SavedApiAddress`), and the state of a search (`ApiSearchState`: which search is current, where it
stands, the Api it found, each change published in order and outside its lock). The rest stays per app: the phone's
Android search and subnet scan; the desktop's mDNS browser, this PC and start of the shipped Api; and how each app shows
the state on its card.

**A mod server that went away (2026-11-15),** for example one restarted on another port from the tray, is noticed in
two ways, both in `AzurLaneModManager.ApiSearch` and used by both apps:

- A request that cannot connect to the found Api at all (refused, or its name no longer resolves) goes through
  `ApiConnectionLossHandler`, which sits under the apps' clients for the found Api (registered with
  `AddFoundApiHttpClient`: the desktop's `ModCatalogClient` and `ApiRequestSender`, the phone's syncs, its update
  check against the mod server and its APK download). Every client for the mod server uses the managed
  `SocketsHttpHandler` without a proxy (`AddLocalNetworkHttpClient`), as Android's own handler does not say what failed. It loses the Api (`ApiSearchState.TryReportLost`: not found) and publishes
  `ApiConnectionLost` once, however many requests failed; the apps search again on it (the desktop's
  `FindModServer`, the phone's `MobileApiDiscovery`). An answer, also an error one, a connection that broke after it
  was made and a cancelled request lose nothing. The request still fails for its page, which says so as before.
- The settings check the found Api each time they show, and both apps before each change of the favourites
  (`IApiDiscovery.CheckConnectionAsync`, `ApiConnectionCheck`): the identity question, with the search's timeout of
  three seconds (one second was tried; a busy mod server or a phone saving power on Wi-Fi could miss it and be searched
  for for nothing). When it does not answer like the Api, it is
  lost the same way. A
  check that takes longer than 100 ms says so (`ApiConnectionCheckChanged`), and the mod server cards show "Checking
  connection…" until it ends; one answered sooner says nothing, so the card does not flicker. Windows takes about two
  seconds to give up on a port where nothing listens, also on this PC, so the state shows on the desktop; on MuMu the
  refusal comes within the 100 ms and the card goes straight to searching.
  The settings' "Restart" (2026-11-30, `ApiRestarter`) sends `POST /server/restart` to the found mod server, on this
  PC or on another machine, waits a second (the old server still answers for a moment after it accepted), asks the
  same address every half second until it answers again, for at most 15 seconds, and then searches, since the
  restarted one read its settings again and may listen on another port. Nothing checks that the old server stopped:
  the tray program's restart is back after about a second. Until the search ends, the mod server cards show
  "Restarting…" with its address (`ApiRestartChanged`), and the button is hidden. The app does not offer the stop:
  its next search would start the shipped mod server again, so a stop on this PC would be a restart (user,
  2026-11-30). The desktop settings read the library's
  maintenance after the check, and the maintenance reads again once the mod server is found, so it shows neither a
  failure nor "not connected" of before.

Checked on the desktop app (the tray restarted on another port: checking, searching, connected on the new port, through
mDNS) and on MuMu (connected at a typed address, the mod server moved: a sync or the settings lost it, the search found
it again through the subnet scan and the sync ran).

**Known limit:** the desktop app looks for its own Api at the default port. When the Api's port is changed
(`Api:Port`), the shipped Api is started but only found through mDNS; without mDNS every search waits for it and ends as
not found (as the phone's scan, which also only tries the default port).

The tray program is a project reference of the desktop app (without using its code), so every build of the app builds it
too, once. After a build, the tray program's build output is copied into the app's `Api` directory; "dotnet publish" of
the app publishes it into the published app's `Api` directory, or into the directory `ShippedApiPublishDir` names
(targets in the desktop app's project file); a publish leaves `appsettings.Local.json` (the developer's own data
directory) out. A release (`Scripts/publish-release.cs`, since 2026-11-16) puts `Api` next to the app's `DesktopApp`
directory instead, so `ShippedApiLauncher` looks in the app's `Api` directory first and then in `..\Api`
([Backlog/release-structure.md](Backlog/release-structure.md)). A self-contained publish of the app (a release's) publishes
the tray program self-contained for the same runtime and as a single file; any other publish leaves it
framework-dependent, as the builds are.

The mod cards: the phone's card shows the install state, which the desktop does not have, so the two cards differ
(user, 2026-10-06). Their common part (the preview, the name and the line under it) is shared since 2026-10-17 (see
"Styling" below); the status part stays the phone's.

### Windows workarounds

Where the app works around how MAUI or WinUI behaves on Windows. After every MAUI update, check each one: remove the
ones the update makes unneeded, and check that the hooks still run.

Faults it works around:

- The library's grid gives WinUI's grid the card width itself (`ModLibraryPage.ShowColumns`, `MinItemWidth`):
  otherwise WinUI takes every card's width from the first card, which asks for the whole width, so there is one column.
- A popup is a layout of its own, not a view around one (`PopupOverlay`): a view around it took every click on the
  page below, hidden or not.
- The filter chooser's card keeps its distance with the grid's padding, not its own margin (`FilterChooserView`): a
  margin cut off the card's right edge.
- An image in a reused card or row is hidden until its new picture is loaded (`FadingImage`): Windows keeps showing
  the old picture until then.
- Check boxes take back the room Windows puts around their box (the `CheckBox` style in `ImportReviewPage`).

Hooks on MAUI's handlers, which stop running without an error when MAUI swaps a handler (MAUI 11 swapped the
`CollectionView`'s): dragging pages and lists with the mouse (`MouseDragScroller`, on `ScrollViewHandler` and
`CollectionViewHandler2`), the app's own gestures (`GestureListener`), and the tweaks for the look and for drops in
`MauiProgram` (the fixed sidebar, no back arrow in the title bar, text fields without a frame, check boxes as wide as
their box, only the app's drop areas taking a file).

Removed with the move to .NET 11 (2026-11-16): `ListItemNamer` and `INamedListItem` (MAUI 11 names a list item after
its view's `SemanticProperties.Description`), and the texts for an empty list drawn over the list (MAUI 11 draws a
`CollectionView`'s `EmptyView`).

## Overview: what it needs (draft, 2026-10-16)

Started 2026-10-16 (user: "Lets start designing the desktopApp. I would like the styling to be similar."). A list of
what the app has to do, gathered from the decisions made so far; to be gone through with the user before anything is
built.

**Mockups first** (user, 2026-10-16: "Before implementing anything, create mockups for everything in the same
artifacts project"): every screen below is mocked up in the same design canvas as the mobile app's mockups, as a
"Desktop app" section (window size 1280 by 800): the shared sidebar, home, the library (and with several mods
selected), a mod's details and editing, the preview editor, the export, the import (start, review, upload), the
settings, the credits and maintenance. Nothing is built until they are agreed.

### Screens

1. **Main window and navigation** (decided 2026-10-16, user: "both, home page like the app, and a sidebar for quick
   navigation"): a home page like the phone's, with status cards and the main actions, and a sidebar to jump between
   the sections (Home, Library, Import, Settings); the floating progress window in its corner, as on the phone.
2. **Connection to the Api.** Normally on the same PC (`localhost`); found the same way the phone finds it, or entered
   by hand (the settings store already has the address). Shown as a status, like the phone's "Mod server" card.
   **The desktop app starts the Api when it is not running** (decided 2026-10-16). The Api is independent of the
   desktop app: it keeps running when the app closes, and the app is only able to start it (user, 2026-10-16).
   How (decided 2026-10-16):
   - **Shipped together.** The desktop app's release holds the Api's program in a fixed place next to its own (for
     example an `Api` subdirectory). As long as the Api stays where it was packed, the desktop app manages it; once it
     is moved, the user manages the Api themselves.
   - **A tray program on Windows** (user, 2026-10-16, as for their other Apis). The Api itself stays headless and
     cross-platform (plain `net11.0`, so it still runs on a Raspberry Pi, where a tray would have no desktop to show
     in). A small Windows-only tray program ships next to it and runs it in its own process (decided 2026-10-16: one
     thing to start, stop and register). Its tray icon shows the Api's status; a double-click opens the desktop app,
     and its right-click menu has "Open the desktop app" and "Stop". It registers itself to start with Windows; the
     desktop app's settings show the same switch. **Built** 2026-10-16 (`AzurLaneModManager.Api.Tray`, see
     [api.md](api.md)), and published into the desktop app's output (its `Api` directory) since step 1.
   - **When the desktop app opens:** it looks for a running Api the way the phone does (this PC first, then the
     network) and uses whichever it finds. Finding none, it starts the tray program next to it; when there is none
     there, it asks for the address (for example an Api on a Raspberry Pi).
   - **An Api on another device** (decided 2026-10-16): the desktop app connects to it like to a local one, but never
     starts it.
   - **A separate Api release**, if there ever is one, comes with a setup page saying how to set it up, for users
     technical enough to get it running themselves.
3. **Library** (decided 2026-10-16: "Style the mod library like in the app"): the catalog as a grid of cards in the
   phone's style (square preview, name, subtitle), without an install state; the same search and type and subtype
   filters; a mod's details open as a page of their own, as on the phone. **Several mods can be selected at once**
   (decided 2026-10-16), to delete or export them together. A click on a card opens its details; Ctrl+click
   selects or deselects a card and Shift+click selects a range, as in Windows Explorer (user, 2026-10-16). How a
   selected card looks (its outline) is tried out in a couple of versions when the selection is built.
4. **Mod details and editing.** Everything the catalog knows (name, category and subcategory, ship, description,
   authors, source), its game files and its preview, editable, with the same validation as the import review (a unique
   name, valid category and subcategory). Deleting a mod (`DELETE /mods/{id}` exists). When the mod server runs on the
   same PC, a button next to the files' title opens the mod's directory in the library in Explorer (since 2026-11-09).
5. **Import** ([importer.md](importer.md)): pick a directory or a file (or drop it on the window), the `ImportPlanner` proposes
   mods, and a **review screen** shows them with their issues; the user fixes what is marked (for example the category,
   a name that is not unique, or approves a mod with files left out) and only valid mods can be accepted. The ready, to
   check, invalid and excluded chips show or hide the mods in that state and a search bar narrows the list further;
   neither changes what is imported. A mod's details open its source directory in Explorer and can import it again: every
   mod from the directory (for a variant, the directory holding the variants) is replaced by what reading it again finds,
   after a dialog names every mod removed and imported; not for loose bundles or a loose game directory, which are not one
   mod's, nor for a review of failed uploads. Then the upload: a draft per mod (`POST /mods/{modId}/draft`, the files and the preview, then the commit), with its progress in the
   progress window. Drafts left over from a cancelled upload are listed (`GET /mods/drafts`) to drop; resuming one is
   for later (user, 2026-10-17).
   Our own format comes first: a directory with `mod-metadata.almm.json` is read from that file and validated
   ([export-and-import-own-format.md](Backlog/export-and-import-own-format.md)). What is imported is any file or
   directory on the user's PC (decided 2026-10-16): it may have been written by our export (a mod, or a mod pack), but
   may as well not, so the import never counts on our format being there.
6. **Preview editor** ([preview-image-display-settings.md](Backlog/preview-image-display-settings.md)): per mod, the
   card's square crop (centre and zoom) and the details page's zoom, with small previews of how the phone shows them.
   Saving the crop also makes the small card image the phone's cards will show.
7. **Export** (decided 2026-10-16): of what is selected in the library. One mod selected exports that mod, as a
   directory with its game directories, its preview and `mod-metadata.almm.json`; several selected export a mod pack
   of them. **A mod pack** (decided 2026-10-16) is a directory of mod directories, each of them as a single mod's
   export (its metadata file, preview and bundles).
8. **Settings:** the theme (as on the phone), the Api's address, starting the Api with Windows, and About > Credits
   (Lucide only: the desktop app does not use Shizuku; see
   [credit-third-party-licences.md](Backlog/credit-third-party-licences.md)). Built 2026-10-17 (see "Current state").
9. **Maintenance:** directories in the Api's library that belong to no mod (`GET` and `DELETE /stale-directories`).
   Built 2026-10-28 (step 8 of "The order to build it in").

### Styling: what it shares with the mobile app

- Already shared through `AzurLaneModManager.Ui`: the colours (`AppPalette`, `AppColors`), the Lucide icons
  (`AppIcons`), the theme (`ThemeService`), the settings store, navigation and dialogs, `AspectRatioView`, and the
  credits list. The progress window (`AzurLaneModManager.Progress.Ui`), the commands (`Mvvm`) and the texts
  (`DisplayedTexts`, with a section per screen) are shared too. Moved from the mobile app on 2026-10-16: the status
  card (`StatusCardView` with its `StatusCard` view model) and the choices of a setting (`ChoiceView`, showing a
  `FilterChip`), in `Ui.Views` and `Ui.ViewModels`. Moved on 2026-10-17, for the settings: the theme's choices
  (`ThemeChoicesView`, `ThemeChoices`) and the credits (`CreditsView`, `CreditsViewModel`, with a list of credited works
  per app). The starting with Windows entry is shared with the tray program (`AzurLaneModManager.WindowsStartup`).
- Moved on 2026-10-17, for the library: the common part of a mod card (`ModCard`, shown by `ModPreviewView` and
  `ModCardTextView`; the phone's `ModListItem` adds the install state around it), the search with the type and subtype
  filters (`ModFilters`, with a `ChipFilter` per filter, `FilterButtonView`, and the popup `FilterChooser` with
  `FilterChooserView`; the phone adds its state filter to the same popup), and the in-place update of a filtered list
  (`FilteredItems`). `ModSearch` was already shared (in `Mods`).
- Built shared on 2026-12-19, for the favourites ([Backlog/mod-groups.md](Backlog/mod-groups.md)): the heart, its filter and the
  notice (`FavouriteHeartView`, `FavouritesFilterView`, `FavouritesNoticeView`) with `FavouritesViewModel`, one per app.
- Per app: the phone's card status and install button; the desktop's sidebar, the import review and the editors.

### What the Api still needs

- ~~**Editing a mod**~~: built 2026-10-16, its details, files and preview, in steps like an upload ([api.md](api.md),
  "Editing a mod").
- ~~**Duplicating a mod**~~ (user, 2026-10-16): so an edited mod can be saved as a new mod; built 2026-10-16
  (`POST /mods/{id}/duplicate`, the files and preview copied on the Api, nothing uploaded again; [api.md](api.md)). The
  desktop app's "save as new mod" duplicates the mod, then edits the copy.
- ~~**The small card image**~~ (upload and download): built 2026-10-20 with the preview's placement (step 5, part 1;
  [api.md](api.md), "The card image and the preview's placement").
- ~~**The version check**~~ ([version-match-check.md](Backlog/version-match-check.md), postponed 2026-10-16): built
  2026-10-21, `GET /version` and the discovery's `OtherVersion` (see "The connection to the mod server").

### The order to build it in (agreed 2026-10-16)

0. The mockups agreed with the user.
1. The window, the home page and the sidebar, the connection to the Api (and starting it), and the settings. Done
   2026-10-17.
2. The library, read only. Done 2026-10-17.
3. The import review and the upload, in five parts (six in the end), each its own commit and test round (user,
   2026-10-17). Done 2026-10-18.
   1. The client for the Api's drafts: `ModDraftClient` (in `ApiIntegration`) starts a draft, sends its files and
      preview, commits or cancels it, and lists the drafts never committed; a refusal the Api names comes back as a
      `ModServerRefusedException` with a `ModServerRefusal` (invalid, not found, conflict; named for drafts only until
      step 4). Tested against the real Api in-process. Done 2026-10-17.
   2. The import's start page: choose a directory or a file, or drop one on the window. Done 2026-10-17:
      `ImportPage` (`ImportViewModel`) with a drop area (a drop from the Explorer; since 2026-11-07 everything dropped
      is read into one review, as are several files chosen with "Choose files", see
      [Backlog/import-several-dropped-items.md](Backlog/import-several-dropped-items.md)) and Windows' own pickers (`PathPicker`); the `ImportPlanner` reads the choice in the background, and the
      review page (`ImportReviewPage`, `ImportReviewViewModel`) lists the proposed mods with how many files and
      directories were left out ("2 files left out" since 2026-12-03); when another section shows by the time the choice is read, the review opens once the
      import shows again. A choice that is gone or cannot be read says so on the start page. Checked in Windows
      Sandbox with a directory of real mods and loose backgrounds; the drop by the user on their PC (the sandbox
      cannot take drops).
   3. The review page, with its validation (see "Import" under "Screens"), in two commits: the review's rules in
      `Importing` (`ReviewedMod`, `ImportReviewValidator`; [importer.md](importer.md), "The review"; done 2026-10-17),
      then the page. Decided 2026-10-17 (user): a mod split from a dump needs a "Checked" tick; picking a loose
      bundle's game directory suggests its category; the list shows each mod's preview as a small picture. The page
      (done 2026-10-17): `ImportReviewPage` with a `ReviewedModItem` per proposed mod, one for as long as the review
      shows. Along the top how many are ready, to approve and invalid; on the left the proposed mods (small picture,
      name, kind, a dot for where it stands); on the right the chosen mod's details: whether it is imported, what
      keeps it from being uploaded, its name and ship, the game directory for a loose bundle, its category and (for
      a skin) how it is animated as choices (`ChoiceView`), the Checked tick for a split mod, and its files. The bar
      along the bottom says how many will be uploaded, with "Mark all as checked" and Cancel. Since 2026-12-03
      the review stays open with the mods left to check or fix, and leaving it asks first, changed or not. Every edit checks all
      mods again. The names taken on the mod server (its mods and unfinished uploads) are read when the review shows;
      when it is not connected or they cannot be read, the page says they are not checked. Since 2026-12-03 a mod server
      found while the review shows is used from then on. The small pictures are
      created one after the other in the background (`ThumbnailCreator`, Windows' own imaging), so a large mod pack does
      not decode every full-size preview. Windows' minimum width of a check box (120) is taken off in `MauiProgram`,
      as the app's check boxes have their label beside them. Checked in Windows Sandbox: the states and counts,
      choosing a loose bundle's game directory, "Mark all as checked", leaving a mod out, and a name used twice.
      Changed 2026-10-22 (user): the planner reads every bundle while the start page shows a count under "Reading …"
      ("Reading the bundles: 120 of 480"), and each file goes to the game path its bundle names, so the game directory
      choice is gone. Since 2026-11-07 a Cancel beside the reading, lined up with the drop area's right edge, stops it
      ("Cancelling…" in the place of the bundles' count, and Cancel disabled, until it has stopped), and the start shows
      again without a review
      ([cancel-reading-an-import.md](Backlog/cancel-reading-an-import.md)). A file line says "named '…' on this PC" in the warning colour when its name or directory says
      another game path. A file that is not a usable bundle is left out of its mod and listed under what was left out,
      with the reason; the mod needs "Approved" first, and its problem box says how many files were left out
      ([game-file-from-bundle-contents.md](Backlog/game-file-from-bundle-contents.md)).
      Added 2026-10-23 (user): a mod without a preview gets one created from its bundles in the background when the
      review shows, one per two logical processors at once (`BundlePreviewCreator`, `CreatedPreviewStorage`). The
      bar says "Extracting previews: 3 of 10", Import stays greyed out until they are done (Import is now greyed out
      rather than hidden whenever it cannot be used), the mod's picture shows a loading spinner until its small
      picture is there, and the details say "Preview extracted from the game files"
      ([previews-from-bundles.md](Backlog/previews-from-bundles.md)). Tried by the user in the app on the PC.
      Changed 2026-10-28 (user): a mod with a found preview shows the loading spinner too, until its small picture is
      made; before, its picture stayed empty meanwhile, which for a large preview took long while previews were
      extracted.
      Added 2026-11-15 (user): a click on the mod's picture shows its whole preview fitted over the dimmed page, read
      from the preview's file only then; a click anywhere or Escape closes it. Only a preview with its small picture
      opens (one Windows cannot read shows nothing). The library's details page does not get it: it shows the preview
      large already, placed as the preview editor sets it
      ([import-review-large-preview.md](Backlog/import-review-large-preview.md)).
   4. The upload. Its progress shows in the shared progress window, per mod, as the phone's sync; after Upload the app
      goes back to the import's start page and can be used meanwhile (user, 2026-10-17: not the mockup's upload page).
      Done 2026-10-18: `ModUploadService` (in `DesktopApp.ModUpload`, tested against the real Api in-process) uploads the
      ready mods one after the other, each as a draft with its files and preview from this PC, then commits it; a mod
      that fails (a taken name, a file that cannot be read, the mod server not answering) does not stop the others, and
      its draft is cancelled when the mod server can still be told. It reports one progress step per mod and publishes
      `ModsUploaded`, after which the import's start says how many were uploaded and which were not and why, and the
      library reads the mod server again. The review's Upload button shows while mods are ready and the review was
      opened while connected; since 2026-11-16 it has the warning colour while one or more mods are to approve, as the upload
      leaves them behind. Since 2026-11-15 the review also says how much the ready mods need on the mod server and
      how much its disk has free (`UploadSizeReader`, `GET /disk-space` every 10 seconds while the review shows), and
      the import is blocked while they do not fit with 500 MB kept free (`DiskSpaceRules.HasRoomFor`); the space is read
      once more when the import starts, see [Backlog/library-storage-in-maintenance.md](Backlog/library-storage-in-maintenance.md). The desktop app shows the floating progress window on every page now (the page template
      of `Progress.Ui`, not on the sidebar), with `DesktopProgressTexts` for the upload ("Uploading mods", "4 of 11
      mods", "Uploading Belfast · Maid"). Two things the template needed on Windows: the window's shell is made only
      after the resources are added (a page made before gets the template later and its content lost the page's view
      model), and the progress window is a layout itself, which lets clicks through while the window and the pill take
      theirs (the view around it took every click on the page below on Windows). Checked in Windows Sandbox: a review
      of 12 proposed mods, "Mark all as checked", 7 uploaded with the progress window, the result line, and the library
      with the new mods; on MuMu, the phone app's pages, the window's minimise button and the pill still take taps.
      A drag over the import's start now says "Import" instead of Windows' "Copy" (the drop is still a copy, so the
      Explorer leaves the source alone). From the user's test (2026-10-18), the review got: a "Left out by the
      importer" row under the list, which shows in the details what the importer put in no mod and why, grouped by
      kind (`LeftOutGroup`, `LeftOutItem`); a mod's details list what was left out of its own directory too (a file
      in a directory several mods share stays only under the importer's row; since 2026-10-28 that list is the mod's
      unused files, which the importer works out, kept with a tick, see [importer.md](importer.md)); the "Import mod" tick in each row of the
      list too, under its kind, and under the picture in the details; the list's rows tinted with a dynamic or Live2D
      skin's colour, as the library's cards are (`AppColors.SubTypeTintFor`, used by both); the Checked tick in the box of the problem that asks
      for it; the review's check boxes take back the room Windows leaves around their box, so they line up with the
      text; larger pictures without a background of their
      own, made to cover their square instead of fitting in it (a fitted picture was stretched, and blurred); the
      mod's whole path; and "Import N mods" on its button (the user imports; that the mods go to
      the mod server is not theirs to know). Since 2026-10-23 the ship is no text field: the review and the
      details page show the mod's ships, which the importer found from a skin's bundles, and a skin without exactly
      one ship cannot be imported. Since 2026-10-27 the user chooses them on both pages (`ShipOrCharacterPicker`): the mod's ships
      are chips with a cross that removes them, and under the search box are the ships found for what is typed (at
      most 8, by English or Japanese name, without the mod's own), chosen by a tap or Enter for the first; a choice
      replaces a skin's ship and adds to any other mod's (`ModShipOrCharacterChooser`). Since 2026-11-15 the search
      offers the characters that are not ships too, except to a skin; a character painting holds one ship or character,
      which a choice replaces, as a skin holds one ship; the title says "Ship" for a skin, "Character" for a character
      painting and "Ships and characters" for any other mod. The details page cannot save a skin
      without exactly one ship either (`ModMetadataValidator.FindShipProblem`, shared with the review)
      ([determine-ship-from-files.md](Backlog/determine-ship-from-files.md)). Since 2026-10-27 a mod's type and a
      skin's animation follow from its files and are only shown, as chips that cannot be pressed, on both pages, no longer
      chosen; a skin's ship is one chip inside its search field ("Set ship"), the ships of any other mod chips above it
      ("Add ship"), and the ships found for what is typed are buttons that Tab reaches: the details page
      refuses an added file of another type than the mod's, or of none (`EditedModFileProblem.OtherKind` and
      `UnsupportedKind`, listed like an unusable file), and gives a skin without a ship the one its added files name
      (`EditedModDetails.FindShips`, `SkinShipFinder`)
      ([mod-type-follows-its-bundles.md](Backlog/mod-type-follows-its-bundles.md)). Since 2026-10-28 the details page
      works out a skin's animation again whenever files are added or removed (`EditedModDetails.ClassifyAnimation`), and
      neither page has a problem for the type or the animation any more: both always follow from the files
      ([mod-type-subcategory-and-tags-overlap.md](Backlog/mod-type-subcategory-and-tags-overlap.md)).
   5. Unfinished uploads: listed on the start page, and they can only be dropped for now (user, 2026-10-17). Finishing
      one means importing its directory again; continuing would need the app to remember each draft's source
      directory on this PC. Done 2026-10-18: `UnfinishedUploadService` (in `DesktopApp.ModUpload`) lists a mod server's
      drafts, leaving out those of an upload that runs now (`ModUploadService` chooses each draft's id before the upload
      starts and tells it, so also a draft the mod server is still starting), so a running upload cannot be dropped;
      it drops them, and publishes `UnfinishedUploadsChanged` when one is dropped. Since step 7, part 8, it also leaves
      out the drafts failed uploads keep. `UnfinishedUploadsViewModel` reads the list when the mod server is found,
      after an upload, when one is dropped, when the failed uploads change and when the import's start shows. The
      start page lists them under the drop area (name, how many files arrived, the last change) with a Drop button each; dropping
      cancels the draft, and one the mod server did not drop stays in the list. The home page's card says how many
      are left and opens the import; it tells "not connected" and "could not be read" apart from "none".
   6. Checking failed mods again (user, 2026-10-18, after part 5). Done 2026-10-18: the mods whose upload failed are
      kept on this PC, so they are still there after a restart: `FailedUpload` (with `ModUploadOutcome` and
      `ModUploadResult` in `AzurLaneModManager.DesktopApp.Uploads`) holds the review's own `ProposedMod` with the edits
      in its draft, the ticks, the chosen game directory (until 2026-10-22; since then the files named otherwise and
      the paths left out instead), why it failed, and the draft it left with the mod server that
      holds it (a draft on another mod server is only dropped once that one is found again). A proposal has one failed
      upload at most, which goes by the proposal's id.
      `AzurLaneModManager.DesktopApp.Uploads.Data` stores them the way `Mods.Data` stores the catalog, in a SQLite
      database of their own (`failed-uploads.db` in the app's data directory, see "Where the app keeps its data";
      migrated since 2026-11-06, `DatabaseSchemas.FailedUploads`), with a table and a set for
      each entity: `FailedUploads` points at its proposal in `ProposedMods` (the draft with
      the user's edits as columns of that row), whose files are in `ProposedFiles` with their place among them; a
      failed upload goes with its proposal, and the proposal with its files. `FailedUploadStore` adds, updates (a mod
      that fails again keeps its proposal, so its failed upload is updated in its place) and removes them one failed
      upload at a time. The
      importer's `ProposedMod` and `ProposedFile` got an `Id` for this, and `ProposedMod` a private constructor EF Core
      uses. The import's start lists them under "Not imported", each with why and a Forget button; "Review" opens the
      review with them as they were reviewed (`ReviewedMod.Factory.Restore` keeps a chosen category when it places the
      files again), each mod's details saying why its last upload failed. The drafts they left on the mod server were
      dropped first at the time; since step 7, part 8, they are kept and the next upload goes on with them. A mod
      reviewed again takes the place of the failed upload it came from (`FailedUploadService`):
      once uploaded it is no longer kept, and when it fails again it is kept with the new reason; while it is being
      uploaded it is not listed or reviewed again. Since 2026-12-03 a failed mod is kept as soon as its upload fails, not
      once the whole upload ends (`KeepResultAsync`). With mods not uploaded or unfinished uploads to list, the drop area
      takes only the height it needs and the lists scroll in the rest. Checked in Windows Sandbox (with the JSON file
      the failed uploads were first kept in): a mod whose bundle was moved away failed, was still listed after the app
      restarted, and once the bundle was back it was renamed in the review and uploaded; the review said why it failed;
      Forget; six unfinished uploads scrolled at the smallest window. Checked on this PC with the database: a taken
      name and a locked file failed, both were kept with their reasons, the database held one row per failed upload,
      proposal and file; once the name was free one was uploaded and its rows went, the other failed again and kept
      its rows, and once the file was unlocked it was uploaded too.
4. Editing and deleting mods (with the Api's edit endpoint), and selecting several, in five parts, each its own commit
   and test round (user, 2026-10-18). Done 2026-10-20.
   1. The groundwork. Done 2026-10-18: the rules of a mod's metadata (a name, a known category and, for a skin, a known
      subcategory, and names compared without their surrounding spaces and letter case) moved from the import review
      into `ModMetadataValidator` in Mods (`ModMetadataProblem`), which `ImportReviewValidator` uses and the editing will
      too. `ModEditClient` (in `ApiIntegration`) edits a mod in the same steps as `ModDraftClient` uploads one (start,
      files, preview, commit or cancel); both send through `ApiRequestSender`, which turns a refusal the mod server
      names into a `ModServerRefusedException`. Tested against the real Api in-process.
   2. Editing the details on the details page: its fields editable, as in the mockup, with a bar saying what changed and
      Discard and Save, and the validation of the import review. The page edits its own copy of the mod, not the
      catalog's. Leaving the page with changes asks first.
      Done 2026-10-18: `EditedModDetails` (in `DesktopApp.ModEditing`) is the page's copy of a mod's details and names
      what changed (`ModDetailsField`; spaces around a value and an empty value are no change); `ModEditService` saves
      it as an edit that keeps every file and the preview, tells the app (`ModEdited`, the library reloads), and says
      why a save failed (`ModEditOutcome`: refused, for a taken name or a mod being edited elsewhere; the mod gone;
      failed), cancelling the edit it started. Tested against the real Api in-process. The page's fields are editable
      (the tags as chips with an entry to add one); its problems are the import review's, a name taken by another mod
      or a draft among them. The changes are the last card of the details (user, 2026-10-18: not floating over the
      fields), with what changed and Discard and Save; Save waits for the problems to be solved, and while it runs the
      fields cannot be changed, discarded or left. Leaving with changes asks first (`ILeaveConfirmation`): by the page's back button, by Windows' arrow in the title bar (hidden since step 7.6) and when the
      sidebar's library is chosen again. Since 2026-12-03 closing the window asks too (`CloseConfirmation`), also while
      an import review is open or an import runs. Checked in the Windows Sandbox against the test Api: the name, the authors,
      the description and the tags were changed and saved (the mod's revision went up, the library showed the new
      name), a taken name was named as a problem, and each way of leaving asked, Discard going back to the library.
   3. The files and the preview (user, 2026-10-18): per file, each row of the game files can be replaced by choosing a
      file or by dropping one on the row, and removed; a drop area of its own takes new files. Which game file a new
      file is (user, 2026-10-19: by its name, or by the game directory it comes from): a file from inside a game
      directory (`live2d/`, letter case ignored, extra words after the name allowed, as the importer has them) goes to
      that game directory; otherwise to the game directory of the mod's files with its name, when they are all in one
      (the same name is often in several, `painting/` and `shipyardicon/`); otherwise the user picks the game
      directory, as for a loose bundle in the import review. A file whose game path the mod has already replaces that
      file. Telling it from inside the bundle is an idea for later
      ([backlog](Backlog/game-file-from-bundle-contents.md)). The preview can be replaced or removed. The upload shows
      in the progress window, as the import's.
      Done 2026-10-19: `EditedModDetails` holds the mod's files as the edit leaves them (`EditedModFile`: kept, replaced
      or added, with the file on this PC) and the preview's change, says what keeps them from being saved
      (`ModFilesProblem`: no files left, an added file without a game directory), and its edit start keeps the
      unchanged files and announces the sent ones. `AddedFileFinder` turns what was dropped or chosen into files: a
      directory gives the files in the game directories below it, so a mod's whole directory can be dropped and its
      preview and notes are left out; since 2026-10-21 a file that is not a Unity bundle is neither added nor taken as
      a replacement, and the page names it ([game-file-signature-check.md](Backlog/game-file-signature-check.md)).
      Since 2026-10-28 it holds the mod's unused files too (`EditedUnusedFile`), which the page lists under the game
      files ("Additional files", "Kept but not used" until 2026-10-29), each with its size, a New or Replaced badge and
      remove; files chosen or dropped there are added under their names, one of the same name gets the new content, and
      the edit names only the removed and sent ones
      ([export-and-import-own-format.md](Backlog/export-and-import-own-format.md)). Without unused files the card is its
      title over a smaller drop area saying "Drop additional files here", with "Choose files" in it (user, 2026-10-29).
      `ModEditService` sends the files and the preview with one progress step each
      (`ModEditProgressKind`; the progress window says "Saving a mod" and which file it sends), and a file that cannot
      be read any more ends the save as `FileUnreadable`. Tested against the real Api in-process. On the page, each
      game file row says whether it is new or replaced and where from, with Replace (Windows' picker, or a file
      dropped on the row) and remove; under the rows the game directory choice shows for files without one, and a
      drop area adds files or a directory (or Choose files). The preview's card has a drop area as the files' one
      (user, 2026-10-19: so it is clear both take drops), saying what happens to the preview, with Replace, and Remove
      by its title; an image dropped on it or on the preview on the left replaces it (user, 2026-10-19), and the page
      shows the new image. `DroppedPathReader` takes the drops from the Explorer, for the import page too. Only the
      drop areas take a drop: the text fields refuse drops, and the window refuses every drag no drop area took
      (before, once a drag had crossed a drop area, the rest of the window went on offering "Copy").
      Found while testing and changed: the rows, the preview's card and the changes' card lay out their text over
      the card's whole width, with the buttons on a line of their own; the page no longer jumps up to the name when
      a row is removed or a picker closes (Windows gave the name field the focus, so what was typed next changed the
      name); every field of the details has a line of its own (user, 2026-10-19: the name first); the fields are 45%
      of the page but at least 440 wide, and the window is at least 1100 by 640 (user, 2026-10-19). Checked in the
      Windows Sandbox against the test Api with Windows' pickers: a file replaced, two added (one from a game
      directory, one placed with the game directory choice), a new preview, saved (revision 3, the files and the
      preview as sent); then a file and the preview removed and saved (revision 4). Drops cannot be tested in the
      sandbox; the user tried them on this PC: a file on a row, a mod's directory and a loose file on the files' drop
      area, an image on the preview's card and on the preview, and the window refusing drags elsewhere.
      Changed 2026-10-22 (user), now that every bundle names its game path inside it
      ([game-file-from-bundle-contents.md](Backlog/game-file-from-bundle-contents.md)): an added file goes to the game
      path its bundle names (`UnityBundleIdentityReader`), whatever it is called and wherever it comes from, and
      replaces the mod's file with that path; when its name or game directory says otherwise, its row says so in
      orange ("Named 'Downloads\duisburg_rigging' on this PC, but the bundle is painting/duyisibao_tex"). So the rows
      no longer take a drop and have no Replace, and the game directory choice is gone, as is the guess from the
      directory or the mod's files with the same name. A file that is not a bundle, a damaged bundle or a file that
      cannot be opened is listed as a row of its own with what is wrong in red, without a dialog, and the mod cannot
      be saved until it is removed (`EditedModFileProblem`, `ModFilesProblem.UnusableFiles`). Each row shows the whole
      game path with the size after it on one line. Checked in the Windows Sandbox with Windows' picker: a renamed
      bundle and one from the wrong game directory replaced the right files with the note, a new one was added, a PNG
      and a cut-short bundle blocked Save until removed.
   4. "Save as new mod" (the mod is duplicated, then the copy edited, see "What the Api still needs") and deleting a
      mod, after asking.
      Done 2026-10-19 (user, 2026-10-19: Save as new mod in the changes card, the page then shows the copy, Delete in
      a card of its own at the end, a copy whose edit fails deleted again): `ModEditClient` also duplicates and
      deletes a mod. `ModEditService.SaveAsNewAsync` copies the mod under the details' name and edits the copy to the
      rest of them (only when more than the name changed); when that edit does not get through, the copy is deleted
      again, and when even that fails the page says a copy with only the new name was left (`CopyLeft`), and marks
      that name as taken at once (2026-10-20). `ModEditService.DeleteAsync` deletes a mod (`ModDeleteOutcome`: deleted, also when it was gone already; in use;
      failed). They publish `ModCopied` and `ModsDeleted` (`ModDeleted` until part 5), and the library reads the
      catalog again. On the page, the
      changes card has Discard, Save as new mod and Save; Save as new mod needs a name other than the mod's, which the
      card says while it is the same. The last card deletes the mod after asking, and the page goes back to the
      library; while it is deleted, nothing on the page can be changed. Tested against the real Api in-process.
      Found while testing and changed (user, 2026-10-19): a game file's row shows its name with the badge, Replace and
      remove on one line, and under it its game directory and size (a replaced file's old and new size); the rows are
      sorted by game directory, then name. Buttons say what they do, without an ellipsis ("Replace", "Choose files",
      "Delete mod"), and the drop areas' hints no longer end in ", or".
      Checked in the Windows Sandbox against the test Api: a changed description with the mod's own name (Save as new
      mod dimmed, with the note), then a new name and Save as new mod (the original kept at its revision, the copy with
      the name and the description, shown on the page), the copy renamed with Save (the name on the left followed),
      and the copy deleted (gone from the catalog and its directory, the library showing the five mods again).
   5. Selecting several mods in the library (Ctrl+click, Shift+click; the selected card's outline tried in a couple of
      versions), with the bar of the mockup: select all, add a tag, delete. The export comes with step 6.
      Done 2026-10-20 (user, 2026-10-19: while cards are selected a plain click selects or deselects too, as in the
      mockup; the bar takes the title row's place and the search and filters stay; the tag is typed in a box in the
      bar): `ModCard.IsSelected` (shared with the phone, which does not select). Ctrl+click selects or deselects a card,
      Shift+click selects from the last card clicked that way to this one and deselects the others, as in Windows'
      Explorer; with cards selected, the bar shows how many, Select all (the cards shown), Add tag, Delete and stop
      selecting, as tall as the title row so the cards do not move. A card the search or the filters hide is
      deselected, so the bar acts only on what is shown. `ModEditService.AddTagAsync` adds a tag to several mods, one
      edit each (a mod that has it already, in any letter case, is left alone), and `DeleteAsync` deletes several; both
      report one progress step per mod ("Adding a tag", "Deleting mods"), go on past a mod that fails, say how many
      failed (`ModBatchResult`), and publish one event (`ModsEdited`, `ModsDeleted`), so the library reads the catalog
      once. Tested against the real Api in-process. While cards are selected each card has a check circle and the
      others are dimmed; a selected card has a 4px ring around it (user, 2026-10-19: the first version, a line on the
      card's edge, "looks awful"; then thicker, without the page showing in the corners): every card lies in a frame
      that is see-through until it is selected, so the card keeps its size, and the card's background is on its inside
      so its rounded edge shows no light line. Delete has Lucide's `trash-2`, the only bin in the font. Checked in the
      Windows Sandbox against its own Api: Ctrl+click, Shift+click, a click while selecting, a tag added with Add and
      with Enter, and two mods deleted after asking (gone from the catalog and their directories).
      Since 2026-11-14 mods have no tags (user): the bar's Add tag, `AddTagAsync` and `ModsEdited` are gone, and so are
      the tags on the details page.
      Added 2026-10-20 (user: hold to start selecting, as on a phone; the gestures bound to the view model's commands,
      not handled in the page's code-behind): holding a card down for half a second selects it. The app has two
      gestures of its own, used in XAML like MAUI's (`DesktopApp.Gestures`): `ClickGestureRecognizer` runs `Command`,
      `ControlCommand` or `ShiftCommand` by the keys held down, and `LongPressGestureRecognizer` runs its command when a
      press stays down without moving more than the 6 pixels after which the mouse drags a list. `GestureListener`
      gives them their behaviour on Windows through a mapping on every view's handler; it follows the press at the
      window's root, so a drag that scrolls the list ends it, and the tap Windows still raises when a held press is let
      go is not a click. A quick second click, which Windows raises as a double tap, is a click of its own. The
      library's view model decides what a click does (`ClickCardCommand`: open, or select while selecting). Checked in
      the Windows Sandbox: a hold selects a card (and a second hold keeps it), a press that moves selects nothing, a
      click while selecting adds a card, Shift+click without an earlier card selects only that one, a click with
      nothing selected opens the details, three quick Ctrl+clicks leave a card selected, and a double click opens the
      details once.
5. The preview editor and the small card image
   ([preview-image-display-settings.md](Backlog/preview-image-display-settings.md)), in four parts, each its own commit
   and test round. Decided 2026-10-20 (user): the editor opens only from a button on the preview's card on a mod's
   details page (2026-10-19), as a page for that mod, with a back arrow to it as in the mockup (no section of its own
   and no list of mods); the editor saves by itself, straight to the mod server, so its button on the details page
   waits until the page has no unsaved changes; the desktop app makes the small card image, a centred one whenever it
   sends a preview (an import, a replaced preview; since step 6, an import of the suite's own format makes it at the
   file's placement), so a mod already on the mod server shows its full preview until it
   gets one; the phone's side is the last part.
   1. The Api: a mod's card crop (a centre point across and down, 0 to 1, and a zoom), the details page's zoom (1 to
      3, 1 = filled) and whether it has a card image, in the catalog and its answers; the card image sent with a draft
      and an edit, as the preview is, copied with a duplicate, and `GET /mods/{id}/card-image`. A replaced or removed
      preview takes its card image with it (the mod server), and starts centred again (the app). The clients in
      `ApiIntegration`.
      Done 2026-10-20: `ModPreviewPlacement` (in Mods: `CardCenterX`, `CardCenterY`, `CardZoom`, `DetailsZoom`, a zoom
      from 1 to 3, to 5 since step 7.2) and `HasCardImage` on a mod, the placement as columns of its row (the catalog's schema 5; an older
      catalog is deleted and filled again, user, 2026-10-20). A draft announces a card image only with a preview and
      gets the default placement; an edit sends the placement and `CardImageChange`, and the mod server removes a card
      image kept while its preview changes; `card.<extension>` sits next to the preview, and a duplicate copies both.
      `ModDraftClient` and `ModEditClient` send the card image, `ModCatalogClient.GetCardImageUri` finds it, and the
      details page's edits keep the placement, or start a new preview centred (`EditedModDetails.ToEditStart`). The
      failed uploads' schema went to 3, as their drafts say whether a card image follows. Tested against the real Api
      in-process ([api.md](api.md), "The card image and the preview's placement").
   2. The desktop app's card image: made from the preview at the crop, 512 by 512, and sent with the import's upload
      and with a preview replaced on the details page; the library's cards show it when the mod has one, and the
      details page applies the zoom.
      Done 2026-10-20: `ICardImageCreator` (in Mods) creates a card image from a preview file and a placement;
      `WindowsCardImageCreator` (the desktop app, Windows' imaging) crops the largest square the zoom leaves, as close to
      centred on the placement's centre as fits, scales it to at most 512 by 512, and saves a JPEG (quality 90), or a
      PNG when the crop has see-through pixels, which a JPEG would turn black. `ModUploadService` reads the preview
      before the draft starts and announces a card image only when one was created (a preview Windows cannot read uploads
      without one); `ModEditService` does the same for a preview replaced on the details page, with the edit's
      placement (a new preview starts centred), sent in the preview's progress step. The library's cards load the card
      image when the mod has one (`ModCatalogClient.GetCardImageUri`), the whole preview otherwise; the details page
      enlarges its preview by the saved zoom around its middle (`ModDetailsViewModel.PreviewZoom`, the image's
      `Scale` in a frame that clips it). The tests use `TestCardImageCreator` (in `DesktopApp.Tests.Support`). Checked in
      the Windows Sandbox (recorded): an import of 13 mods, Admiral Hipper's see-through preview getting a PNG card
      image (322 KB, next to its 761 KB preview) shown on its card, a preview chosen for a mod on its details page and
      saved, which made a JPEG card image (25 KB) the library showed, and a zoom of 2 set on the mod server shown on
      the details page. Found after the commit: the library gave the details page the address its card showed, which
      had become the card image, so a mod with one showed its card image as the whole preview; the library now gives
      the details page the whole preview's address (checked again in the Windows Sandbox, with the zoom).
   3. The editor, as in its mockup: the Card tab (drag, the scroll wheel and a
      slider to zoom, the square always filled, Reset) and the Details page tab (the zoom, with an upright and a
      sideways preview), the whole image with the card's part marked, the small previews of how the phone shows them,
      and Save, which edits the mod with the crop, the zoom and a new card image.
      Done 2026-10-20: the crop is worked out in one place for the editor and the card image
      (`ModPreviewCrop.Factory.Covering`, `ModPreviewPlacement.FindCardCrop`). The preview's card on the details page
      has Edit position ("Change preview display", across the bottom of the card, since step 7.3), dimmed until the preview has loaded and while the page has unsaved changes; it opens
      `PreviewEditorPage` (`PreviewEditorViewModel`) with the mod and its loaded preview. The Card tab shows the square
      (`CroppedImageView`), dragged with the app's own `PointerDragGestureRecognizer` (MAUI's pan follows only touch on
      Windows) and zoomed with `WheelGestureRecognizer` (0.1 a notch) or the slider, a zoom to the hundredth; the centre
      is kept where the square stays filled, so dragging back at an edge works at once. The Details page tab shows an
      upright page the image covers and a sideways one with the image in a band as wide as its shape makes it (from 10% to 66% of the width, its edges fading into the page and the cards over its right end, as in the Android app), both
      enlarged by the zoom. The panel shows the whole image with the card's part marked (`CropOverviewView`) and the
      phone's small card next to the portrait details page (the card as tall as the page), and the landscape details page under both, as wide as the two together. Under each is its shape in italics: "Card", and the 20:9 screen the details pages assume (the most common phone shape), because they differ per screen. The frames, the panel (30% of the width) and the results grow and shrink with the window and keep their shapes (`ShrinkToHeightView` narrows them where the height runs out; the whole image and the results share the panel's height), so everything fits a window of the smallest size. Reset puts the tab's values back to the mod's saved placement (since step 7.2). Save edits the mod
      with the placement and a card image made from the preview at the new crop (`ModEditService.SavePlacementAsync`,
      the rest of the mod kept), goes back to the details page, which shows the saved mod (`ModEdited`), and the
      library's card shows the new card image. Leaving with a placement not saved asks first (the page's back arrow,
      Windows' arrow until step 7.6, the sidebar). Checked in the Windows Sandbox (recorded): the wheel zoom, a drag, the Details page
      tab and its slider, the question on leaving, Save (a new revision, the placement and a new card image on the mod
      server), the details page's zoom and the library's card; found and fixed while testing: a scaled image is not cut
      off by a border, only by a grid that clips; the details frames were too wide for the smallest window; a click on
      the back arrow's icon itself was lost (the icon now lets clicks through).
   4. The phone: the sync downloads the card image, the library's cards show it (the full preview when there is
      none), and the details page applies the zoom. Tested on MuMu.
      Done 2026-10-20: `ModSyncService` downloads a mod's card image first (`GetModCardImageRequest`, kept as
      `card.<extension>`), then its preview and files, and drops both images of a mod with a new revision so they
      are fetched again; `LocalModStorage` finds the card image and stamps it with the time it was noticed, as the
      preview (`StampImages`). `ModListItem` keeps the whole preview for the details page and shows the card image on
      the card (the preview while there is none); the details page enlarges its preview by `DetailsZoom` inside a
      frame that clips it. Tested in `ApiChangeTests` and `LocalModStorageTests`. Checked on MuMu (recorded) against a
      test Api with the sandbox's catalog: 13 mods synced with the two card images, Admiral Hipper's card showing the
      editor's crop, its details at a zoom of 1.55, and after the zoom was set to 1 on the mod server, the new
      revision's images downloaded again and the whole preview shown.
   Step 5 done 2026-10-20.
6. The export, and the import of what it writes
   ([export-and-import-own-format.md](Backlog/export-and-import-own-format.md)), in four parts, each its own commit
   and test round, on `feature/desktop-export` from `feature/desktop-preview-editor` (user, 2026-10-20: neither
   merged yet). Decided 2026-10-20 (user): the importer's part is the last part of this step; no zip for now, only
   directories; the metadata file keeps the catalog's details, the game files (game path, hash, size), the preview
   file and the preview's placement (the card's crop and the details zoom), with a format version, but not the card
   image (made again from the preview and the crop) nor the mod server's id or revision; an export whose directory
   exists already is refused, and nothing is overwritten.
   1. The format: `mod-metadata.almm.json`'s fields and version, written and read by one shared type, and checked when
      it is read (a known version, every listed file present with its size and hash, the preview present when
      named). Tested on its own.
      Done 2026-10-20: `ModMetadataFile` (with `ModMetadataFileEntry` per game file) in Mods, next to
      `ModDirectoryLayout`, whose layout the directory has; `ModMetadataFileWriter` writes it (indented JSON, the web's
      camelCase names) and `ModMetadataFileReader` reads and checks it (`ModMetadataFileReading`, with a
      `ModMetadataFileIssue` per `ModMetadataFileProblem`). The details are left to the import review, which checks
      them as any proposed mod's, so a file with an unknown category can still be fixed there; the version is read
      first, and only version 1 is read. The game paths come back as the catalog writes them ("AssetBundles/...",
      also from "live2d\x"), the hashes in lowercase; text in any script is written as it is. A game path with a
      control character is no game path anywhere now (`ModDirectoryLayout.GetRelativeFilePath`, the Api's too). The
      fields are in the backlog item. Tested in `ModMetadataFileTests`.
   2. The export's service: the selected mods' files and previews are downloaded from the mod server into a directory
      of their own, one directory per mod (named after the mod), with the metadata file; several mods are a mod pack,
      a directory of such mod directories. Progress in the progress window, one step per mod; a mod that fails does
      not stop the others, and what it wrote is deleted. Tested against the real Api in-process.
      Done 2026-10-20: `ModExportService` in a project of its own (`DesktopApp.ModExport`). One mod is exported into
      a directory named after it (`ModDirectoryLayout.GetSafeName`), several into the mod pack's directory, each in a
      directory named after the mod (names that come out the same get " (2)"); an export whose directory exists, or
      whose destination does not, does not start (`ModExportStatus`). The export is written into a working directory
      next to it (`.almm-export-<id>`) and moved into place when done, so a directory that takes its name meanwhile is
      neither written into nor deleted; device names Windows keeps for itself get an underscore ("Con_"). Each mod's
      game files are downloaded to their places and checked against the catalog's hashes, the preview is named for
      what the mod server says it is, and
      `ModMetadataFileWriter` writes the metadata file; a mod that fails (`ModExportOutcome`: the mod server, or
      writing on this PC) has its directory deleted, and a mod pack none of whose mods was exported is deleted too. The
      downloads stream into the files (`ModDownloadClient`, through `ApiRequestSender.SendForDownloadAsync`, which
      hands back the answer once its headers arrive); a mod server that stops sending for a minute fails the mod. The
      progress window says "Exporting mods", the count and
      "Exporting Belfast · Maid". Tested in `ModExportServiceTests`.
   3. The export's dialog, as in the mockup: Export in the library's selection bar opens it over the library, with the
      mods' names and size, the mod pack's name (for several), where to save (Windows' directory picker), what is
      written, and Cancel and Export. Tested in the Windows Sandbox (recorded).
      Done 2026-10-20: `ModExportDialogView` on the library's page, for `ModExportDialogViewModel`, opened by Export in
      the selection bar (the selection stays). Its title says what is exported ("Export Admiral Hipper", "Export 3
      mods as a mod pack"; the mods' names and size under it were left out, user 2026-10-20: not needed); a mod pack
      needs a name before Export can be used. Where to save is typed or chosen with Windows' directory picker
      (`PathPicker`); it starts as the user's Downloads directory, and the place an export is saved to is remembered
      for the next one, also after a restart (`Setting.ExportDirectory`, user 2026-10-20). The tree of what is written
      starts with that place and shows in it each mod's directory with everything in it, as the Explorer lists it
      (directories first, then files, each by name; Windows' `\`): the game files in their directories, the additional files, the metadata file and the preview (`ModExportService.GetModDirectoryNames`,
      the names the export uses). A destination that is not there (or is not a full path), or an export directory
      that exists, is said under the place and Export stays dimmed (`ModExportService.FindRefusal`); so is an export
      still running, until its message is closed. Export closes the dialog; the progress window shows the export, and
      a message says how it ended, with "Open directory" (`DirectoryOpener`, in Explorer) when any mod was exported.
   4. The import of our format: a directory with the metadata file, or a mod pack of them, is recognized before any
      other layout, its file is checked, and the proposed mod takes its details and placement from it; the upload
      sends the placement, and the card image is made at that crop. Tested on its own and in the Windows Sandbox: an
      export imported again on an empty mod server comes back as it was. In two commits (2026-10-20):
      - The placement on upload: `ModDraftStart.PreviewPlacement` (by default centred) goes to the draft and from it
        to the new mod (the Api refuses one outside its limits; the catalog's schema 6), `ModUploadService` makes the
        card image at it, and a failed upload keeps it (the failed uploads' schema 4). Tested in `StartDraftTests`,
        `CommitTests` and `ModUploadServiceTests`.
      - The import: decided with the user, if the metadata file is there, the mod is what it says and nothing else is
        looked for; other files in the directory are still shown as left out. `MetadataFileRecognizer` runs first on
        every directory (a mod pack is a directory of them); a broken metadata file makes an invalid mod, and what
        changed since the export (a missing or changed file, a missing preview, a placement out of range) needs the
        user's tick, with one sentence that counts what changed ("Changes compared to metadata file: 1 file changed, no
        preview. ..."); the mod's file list marks the changed files and lists the missing ones, in the warning's
        colour (the failed uploads' schema 5). The tick is now called "Approved", also for a mod split from a dump
        (user, 2026-10-20; it was "Checked"). `ModMetadataFileReader` now reads synchronously, as the planner does.
        Tested in `OwnFormatTests`.
      The round trip was tried by the user on their PC (2026-10-20): a mod pack of 4 exported mods, imported again on
      an emptied mod server, came back with its details and placements; files added to an exported mod showed as left
      out, a changed preview was taken, and a changed bundle asked for the tick.
   Step 6 done 2026-10-20.
7. Finishing, before the desktop app is called complete (user, 2026-10-20), on `feature/desktop-finishing` from
   `feature/desktop-export`, each its own commit:
   1. The library says when the mod server is not connected
      ([library-says-when-not-connected.md](Backlog/library-says-when-not-connected.md)).
      Done 2026-10-20: the `CollectionView` never drew its `EmptyView` on Windows, so the page shows the texts for no
      cards itself (`HasNoCards`); not connected gets a heading, a line and "Search again" (`SearchAgainCommand`), and
      the library loads again on every change of the search. Tested in the Windows Sandbox (recorded). Since the move to
      .NET 11 (2026-11-16) MAUI draws the `EmptyView`, so these texts are the list's `EmptyView` and `HasNoCards` is gone.
   2. The preview editor's fixes and a zoom of up to 5 ([preview-editor-fixes.md](Backlog/preview-editor-fixes.md)).
      Done 2026-10-20: the wheel zooms the tab that shows, anywhere over the editor's dark area;
      `ModPreviewPlacement.MaximumZoom` is 5; Reset goes back to the mod's saved placement; the images laid out larger
      than their frames take no input, so they no longer take the clicks over the tabs. Tested in the Windows Sandbox
      (recorded).
   3. Paste a mod's preview from the clipboard ([paste-preview-from-clipboard.md](Backlog/paste-preview-from-clipboard.md)).
      Done 2026-10-20: "Paste clipboard" on the preview's card, dimmed while the clipboard holds no picture or
      image file (`ClipboardImageReader`, following the clipboard's changes); a copied file is used as it is, a picture
      is written as a PNG to `PastedImageStorage` (MAUI's cache) and deleted once the edit is done with it. No Ctrl+V.
      The card's buttons were renamed with it (user, 2026-10-20): Replace is "Choose file", and Edit position is
      "Change preview display", a blue button across the bottom of the card. Tested in the Windows Sandbox (recorded).
   4. The screens' lag when they open, measured first ([desktop-screens-lag-when-opened.md](Backlog/desktop-screens-lag-when-opened.md)).
      Done 2026-10-21: only a screen's first open in a run lags, and a Debug build is clearly
      slower. The worst, Import's, was mostly EF Core's first use of the failed uploads'
      database on the window's thread; the database is now prepared in the background when the app starts
      (`FailedUploadStore.PrepareAsync`), and Import's first open is as quick as a later one. What starts with the app is now an
      `IStartupJob` registered in `MauiProgram`, run by `App.OnStart` (the mod server's search is one too). The library's first open and
      the details page's are left as they are (user, 2026-10-21). Timed in the Windows Sandbox.
   Four more, added by the user on 2026-10-21, each its own commit:
   5. The black line along the window's edges ([desktop-window-edge-line.md](Backlog/desktop-window-edge-line.md)).
      Done 2026-10-21, kept as it is: it is Windows 10's own one-pixel window border (Notepad has it too), which an app
      cannot change there.
   6. Hide Windows' back arrow in the title bar; every pushed page brings its own way back
      ([desktop-title-bar-back-button.md](Backlog/desktop-title-bar-back-button.md)).
      Done 2026-10-21: the toolbar's `BackButtonVisible` mapping keeps the arrow hidden (`MauiProgram`). Tested in the
      Windows Sandbox.
   7. Choosing "Skin" fills in how it is animated from the mod's files, in the import review and on a mod's details
      page ([infer-skin-animation-on-category-change.md](Backlog/infer-skin-animation-on-category-change.md)).
      Done 2026-10-21: `SkinAnimationClassifier` (in Mods) holds the rule the importer used; the review fills it in when
      a mod becomes a skin again, the details page when a mod without a subcategory becomes one. Tested in the Windows
      Sandbox (recorded). With it, the "How it is animated" row stays on both screens for the other kinds, dimmed, so
      choosing a category no longer moves the scrolled page under the mouse. Replaced 2026-10-27: the category and
      the animation are no longer chosen, so neither screen fills them in when a mod becomes a skin.
   8. Continue a failed upload's draft: only the files that did not arrive, or that changed on this PC since, are sent
      ([continue-unfinished-uploads.md](Backlog/continue-unfinished-uploads.md)).
      Done 2026-10-21: the Api changes a draft's details (`PUT /mods/{modId}/draft`, see [api.md](api.md)). A failed
      mod keeps the draft it started, by the id the app chose for it (also when the start's answer never arrived), with
      its failed upload (`FailedUploadService.GetLeftDraftsAsync`). Its next upload to that mod server
      (`ModUploadService`) sends the details as they are now; reads what arrived from the drafts list and sends only
      the files that did not arrive, or whose SHA-256 on this PC differs, then the preview and the card image again.
      When the draft is gone, a new one starts under its id. Kept drafts are not listed as unfinished uploads, and in
      the review they do not make their own mods' names taken. A forgotten failed upload's draft becomes an unfinished
      upload, to drop.
8. Maintenance. Done 2026-10-28: the settings' "Library > Maintenance" row says how many leftover directories (the
   Api's stale directories) there are and their size, and opens "Library maintenance" (`LibraryMaintenancePage`,
   `LibraryMaintenanceViewModel`), as in the mockup: each directory with its files and size ("empty" without any),
   and "Delete all 2 · 2.9 MB", which asks first and then deletes them (`DELETE /stale-directories`). Directories that
   could not be deleted (a file in use) are counted in a message, and the list is read again. The settings and the page
   read the list each time they show (`StaleDirectoryClient`, `GET /stale-directories`); not connected, or a list that
   cannot be read, says so instead. The home page's maintenance tile shows the settings with this page on top
   (`NavigationService.PushAsync` does nothing for a page already in the stack). Tested in the Windows Sandbox with two
   leftover directories: the row, the page, deleting both, and the home tile. Since 2026-11-15 the page starts with the
   library's size and the disk's free and total space (`ModServerStorage`, `GET /library-storage`), the free space in
   the warning colour when the disk is almost full (`DiskSpaceRules`). Since 2026-11-16 almost full is less free space
   than the user's threshold, 5 GB unless set (0: never), which a row under the storage changes
   (`Setting.DiskAlmostFullGigabytes`, kept by the desktop app; the mod server only reports the space). That row and
   the settings' mod server address are typed in place, not in a pop-up (`InlineValueEntry`, `InlineValueEntryView`,
   also on the phone): a click slides a field open between the title and the description, with Save or Connect and
   Cancel; Enter takes the value too, and a click on the open row does nothing. A value that is not taken (not a whole
   number, or no mod server at the address) keeps the field open with a warning line under the description. Since
   2026-11-16 the page also has "Ship and character lists" (`FetchableResourcesViewModel`, `FetchableResourceClient`):
   each list's version on the mod server and its last fetch since the mod server started (time and outcome; one that did
   not take the list in is in the warning colour), and "Fetch now" (`POST /fetchable-resources/refresh`), after which
   `FetchableResourceVersionService.CheckAsync` has the app read lists that changed. It is read when the page shows, when
   the mod server is found, and after "Fetch now". The Android app does not show it. Since 2026-12-24 an import and
   "Import again" first have the mod server fetch what it did not fetch in the last five minutes
   (`OutdatedResourceRefresher`): the progress window says that the mod server is busy with it once it takes longer than
   half a second, and after 15 seconds, or when it fails, the import goes on with the lists the mod server holds.

### Open questions

None at the moment.
