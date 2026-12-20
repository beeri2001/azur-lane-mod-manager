# MobileApp UI

Screen/flow planning for `MobileApp`'s real UI (replacing the current debug buttons - see
[use-cases-and-epics.md](use-cases-and-epics.md)'s epics table). Grounded in
[domain-model.md](domain-model.md) and [mobile-api-contract.md](mobile-api-contract.md) - read those first.
`DesktopApp`'s UI gets its own doc.

## Scope

Primary purpose: browse the synced mod catalog and apply/remove mods against the real Azur Lane install.
**Not** for importing new mods - that stays `DesktopApp`'s job (it's the one with the files on the PC to
import from). **Decided 2026-09-25 (user), then hardened 2026-09-26: the phone toggles install/uninstall
itself, and only the phone** - `DesktopApp` cannot set install state at all, since you're standing right
next to the phone the mod actually lives on and having to go find a PC just to toggle a mod off would be a bad
experience, and the desktop/Api having a say over what is installed was explicitly ruled out. Built 2026-09-27:
see [domain-model.md](domain-model.md)'s "Install state" and
[install-mods-on-the-phone.md](Backlog/install-mods-on-the-phone.md).

Offline use: the phone syncs **all** mods from the Api, file bytes included (decided 2026-09-25, user - see
Decisions), so switching mods around works with the Api unreachable. Restoring a character's default look
is just deleting the modded file: the game then re-downloads its own genuine copy (see the
`game-auto-repair-behavior` memory), so no default file needs to be stored or synced.

## Flows / screens

1. **Shizuku form (the single place for everything Shizuku).** Decided 2026-09-25 (user): all Shizuku
   management lives in one form, and that form is simply opened whenever Shizuku isn't available - at
   startup, or when a Shizuku-related error happens mid-use. It is not a separate onboarding gate plus a
   separate settings section; the settings screen (8) just links to this same form. It reuses the existing
   `ShizukuState` machine (NotInstalled / NotRunning / PermissionRequired / PermissionDenied / Ready), whose
   states are all verified - see `shizuku-file-access-plan` memory - so it shows the current state, what to
   do about it, and the action button for it (get Shizuku / open Shizuku / grant permission). The
   mid-use trigger already exists in the file layer: every Shizuku failure surfaces as the one
   `AzurLaneFileAccessUnavailableException`, which by design means "send the user to Shizuku setup", so the
   app catches that in one place and opens this form (since 2026-10-15: `GameFileAccessFailureHandler`, the
   `ICommandFailureHandler` every asynchronous command asks before it reports a failure; see
   [central-shizuku-unavailable-handling.md](Backlog/central-shizuku-unavailable-handling.md)). Once the state becomes
   `Ready` the form can close.
   It can be dismissed: Shizuku is only required when actually touching the game's files (see Decisions).
   **Built 2026-09-25** (`ShizukuPage`, XAML, bound to `ShizukuViewModel`, opened through `ShizukuFormLauncher` /
   `INavigationService`) and verified on the MuMu
   emulator: opens at startup when Shizuku isn't running, follows the live state (stopping Shizuku while it
   is open switches it to "not running"), closes by itself when Shizuku becomes ready, and opens on demand
   from a "Shizuku settings" button (since 2026-10-13: from the home page's Shizuku status card). The mid-use trigger (catching `AzurLaneFileAccessUnavailableException`
   and opening the form) is wired in the debug page but not exercised yet, since the debug test services
   catch their own errors; the real screens will exercise it.
   **Changed 2026-10-13** ([shizuku-form-opening-redesign.md](Backlog/shizuku-form-opening-redesign.md)): the form no
   longer opens at startup. It opens from the home page's Shizuku card, from the settings' "Shizuku" button, and when an
   install or uninstall cannot reach the game's files: the library and the mod details page recognise the
   `AzurLaneFileAccessUnavailableException` inside the installer's failure and open the form where they used to show
   "Could not install". The check of the installed mods stays quiet.
2. **Api connection.** Discovery status (searching / found `<name/IP>` / not found), manual-IP entry as the
   fallback (see [architecture-overview.md](architecture-overview.md)), and a persistent "working offline
   from cache, last synced `<time>`" banner when the Api isn't currently reachable - the local SQLite cache
   means the rest of the UI should stay usable in that state, just not able to apply new changes.
3. **Mod list (primary screen).** Reads from the local cache. Per mod: name, ship/skin (once mods are linked
   to the ships, see [domain-model.md](domain-model.md), "Ships") or `Category` otherwise, and install status (Not installed / Installed / Pending /
   Broken install / No longer applied - see the install states in [domain-model.md](domain-model.md)). When the
   library's check of the installed mods cannot reach the game's files, every card says "Unknown - Shizuku
   unavailable" instead, until a check succeeds (since 2026-10-15).
   Manual refresh/sync action. Needs an explicit empty/first-run state
   (no cache yet and Api unreachable) distinct from "cache exists but is empty".
   **First version built 2026-09-25** (`ModListPage`, XAML, reached from the home page's "Mod library" button):
   lists the mods from the local SQLite catalog as a grid of cards (user's request: more modern, quicker
   overview): a preview area (a letter placeholder until preview images exist), a colour-coded status chip
   (since 2026-11-17 it fades in when the library's check reaches the mod), the name, and character/category plus file count. The column count follows the screen width and, since 2026-10-13, the card size chosen in the settings (2 on a phone
   in portrait). It also has an empty state. Verified on the MuMu emulator with sample mods (one per status, added from the debug
   page's "add sample mods" button, since syncing with the Api didn't exist yet). **Sync built 2026-09-25:** the home
   page has a "Library" chip that shows the sync state (it starts by itself when the Api is found, and tapping it syncs
   again, or since 2026-12-03 searches for the mod server when none was found), and cards show the mod's real preview image once it is on the phone (the letter placeholder until then, and
   for mods without a preview). Not built then: tapping into a mod (it opens the mod details page since the UI redesign, 2026-10-13); still not built: a refresh on the library page itself.
   **Filters (built 2026-09-25, user's request):** a search box (broad since 2026-09-26: every word typed must appear
   somewhere in the mod's name, ship, category, subcategory, description, authors or file names; case, accents and
   word order do not matter, and there is no ranking, see `ModSearch` in Mods) plus a State, a Type and a Subtype filter (Subtype: static, dynamic, live2d; added
   2026-09-25 so skins can be filtered by how they are animated). They apply live as they change, with no filter
   button. The State options are generated from the `ModListStatus` enum, without "Installing" and "Uninstalling"
   (user, 2026-10-13: they last only a moment, so they are no use to filter on); the Type and Subtype options come
   from the categories and subcategories that occur in the catalog (free-form strings, not enums); the lists are alphabetical
   with "All ..." first. On a narrow (portrait) screen the three buttons share one row, so while nothing is chosen a
   button just says "State", "Type" or "Subtype" (the popup still lists "All ..."); a chosen value is shown in full.
   "Installed" shows every installed mod, also one whose card says "Update available" or "Deleted from mod server" (2026-12-20).
   The favourites filter (2026-12-19), a heart with the number of favourites, stands next to the search box and has no name in the
   button, so the other three keep room for theirs on a narrow screen ([Backlog/mod-groups.md](Backlog/mod-groups.md)).
   The search box shows "X of Y mods" at its right end. The filters are kept when leaving and returning to the page.
   **Height (2026-10-13, user: the header and filters were too tall):** the search box and the filter buttons are less
   tall, the count has no line of its own, and in landscape the filters lie next to the search box in one row (in portrait
   under it), so the height is for the cards. The navigation bar (title and back button) is less tall in landscape
   as well, on every page. See
   [Backlog/library-header-height.md](Backlog/library-header-height.md).
   **Styling (2026-09-25, user's feedback that it looked stiff):** each filter is a compact rounded button that
   shows the current choice, tinted in that choice's colour; tapping it opens a popup (a dimmed backdrop and a
   rounded card, closed by tapping outside or with the back button) listing the options, each with its colour.
   The card is as tall as its options and they scroll when the page is not tall enough for all of them (the phone
   held sideways); the dimming covers the page up to the screen's edges, also the strip a phone keeps free for the camera
   cutout, but not the title bar.
   State options use the status colours (the same as the cards' chips), the type options have no colour of their own
   (user, 2026-09-25: colours for mod types are not needed; they use the neutral filter grey), the
   subtypes have fixed colours (static grey, dynamic sky blue, live2d pink) that also tint the text area of the
   card faintly (static cards stay plain, like cards without a subtype), the
   search box is a rounded field, and the cards have coloured placeholders. All colours are defined once, in
   `AzurLaneModManager.Ui.Theme.AppPalette` as hex codes in groups (`AppPalette.Status`, `.Surface`, `.SubType`,
   `.Text` and so on; so the desktop app can reuse them), wrapped as MAUI
   colours by `AppColors` in `AzurLaneModManager.Ui` (shared with the desktop app); shared button/chip styles are in
   its `Theme/Styles.xaml`. Do not hardcode colours
   in pages. Status is always shown as a coloured rounded background with white text (never coloured text). The UI
   avoids borders (user's preference): surfaces are told apart by their fill (grey cards, tonal secondary buttons,
   tinted filter buttons, a plain search pill) and every `Border` sets `StrokeThickness="0"`.
   The filters are not the MAUI `Picker`, and not a platform action-sheet either (which cannot be coloured): on Android a
   `Picker` opens its dialog whenever it gains focus, and after navigating away and back it reopened by itself (we saw
   it, once with two dialogs stacked). This matches known MAUI issues, closest
   [dotnet/maui#14211](https://github.com/dotnet/maui/issues/14211) ("unintended focus control in
   NavigationPage and Shell": the picker gets focus and opens its dialog under a `NavigationPage`, not under
   `Shell`; closed, but I could not confirm it is fixed). Related:
   [#24862](https://github.com/dotnet/maui/issues/24862) (fixed in .NET 9 SR9, modal navigation only),
   [#8130](https://github.com/dotnet/maui/issues/8130), [#15394](https://github.com/dotnet/maui/issues/15394)
   (older Android versions). Calling `Unfocus()` when the page disappears did not help. Not tried: switching
   the app to `Shell`, or the commonly quoted custom-Picker workaround. Seen on the MuMu emulator (Android 12)
   only, not on a phone. Use this popup approach for any future dropdown too.
4. **Mod detail.** Full metadata (description, author, character/skin, target files); a minimal version of this is built
   (`ModDetailsPage`, opened by a small button on every card, or automatically when installing hits a problem) - see
   [install-mods-on-the-phone.md](Backlog/install-mods-on-the-phone.md). The install/uninstall toggle itself lives on the
   card, not this page: tapping a card installs or removes it directly, no confirmation popup (decided 2026-09-26).
   While the library's check has yet to finish with a card's mod, the card does not react to taps (2026-12-06).
   **Rebuilt 2026-10-13** ([main-form-ui-redesign.md](Backlog/main-form-ui-redesign.md)): the mod's preview is the
   background of the whole page, which opens as a modal page over the whole window (so it has no navigation bar, and
   nothing shifts while it opens and closes) with a round back button; over it the name, a line with the
   ship, the type and the number of files, the state with an **Install** / **Uninstall** button (the page can now
   install and uninstall a mod too), a tinted card for what stopped an install with "Replace ... and install" inside
   it, "About", and a card with the authors and the files (closed to "N game files", a tap shows the list).
   Portrait puts all of it at the bottom of the page under the image; landscape puts the head in the image's
   bottom-left corner and the cards on the right. Since 2026-12-08 the page follows the theme: the image fades into
   white with light cards in the light theme, and into the dark page with dark cards in the dark theme. What a
   card tap and the page's buttons do is in one place, `ModInstallActions`. Since 2026-12-03 a mod with a broken install
   or no longer installed has **Uninstall** next to **Install**. Since 2026-12-20 a heart to the right of these buttons adds the
   mod to the favourites or takes it out; the home page has a card that installs or uninstalls all favourites
   ([mod-groups.md](Backlog/mod-groups.md)).
5. **Apply/remove progress + result.** Triggered by tapping the card: writes the mod's already-synced local files via
   the existing Shizuku writer, and records the result purely locally - there is no report to the Api, by decision (see
   `mobile-api-contract.md`). Built: a multi-file mod that partially succeeds (or an install/removal cut short by the
   app closing) ends in the **Broken install** state; retry is done by tapping the card again. Not built: naming which
   specific file(s) failed, or a **Revert** action distinct from retrying.
6. **Sync status.** Shows the full-library sync (see Decisions): progress, last synced time, and anything that
   needs attention. Storage limits and optimizations for it are deferred, see below.
7. **Conflict resolution.** When the same mod changed on both the phone and the Api, the user is informed and
   must choose - never resolved silently (2026-09-25, user). Per conflicting mod, show both versions (what
   changed, when) and offer: keep the phone's, keep the Api's, or keep both by duplicating one as a renamed
   mod with a new `Id` so it can be consolidated later. A mod deleted on one side and changed on the other
   gets the same three choices, worded for that case. It shows what changed on each side, not just
   "conflict". Only metadata and file changes conflict; install toggles never do. See
   [domain-model.md](domain-model.md)'s "Change tracking and conflicts".
8. **Settings.** A link to the Shizuku form (1), Api reconnect / forget-and-rediscover, manual cache clear.
   **Theme built 2026-09-25** (user's request): `SettingsPage`, opened from the "Settings" button on the home page, has
   a Theme section with three choices: "Follow device" (the default), "Light" and "Dark". The choice applies at once,
   is remembered (`Setting.Theme`, through the settings store) and is applied again at startup (`ThemeService`, which sets
   `Application.UserAppTheme`). While the choice is "Follow device", the app changes with the phone's theme even
   while it is open. The rest of this screen was not built then: the Shizuku link and the mod server's address came on 2026-10-13 (below); a cache clear is still not built.
   **Since 2026-10-13** (the home page of the UI redesign, [main-form-ui-redesign.md](Backlog/main-form-ui-redesign.md)):
   the screen opens from a gear in the home page's navigation bar, and the "Server address" entry moved here from the
   home page, as a plain button under "Connections". The Shizuku form opens from the home page's Shizuku card, and
   from a "Shizuku" button under "Connections" too.
   **Restyled 2026-10-13** like the mockup: two sections with small upper-case headers. "Appearance" has a card with
   the theme as three choices next to each other (`ChoiceView`, the chosen one tinted in its colour), and a card with
   the mod card size: Small, Medium or Large, a preview of made-up cards and the number of columns that gives on
   this phone ([mod-card-size-setting.md](Backlog/mod-card-size-setting.md)). The library's columns follow that choice
   (`ModCardSizeService`), and a card's preview is a square frame at every size. "Connections" is one card with two
   rows, each a title, a line saying where it stands and an arrow: "Mod server address" ("Found automatically ·
   192.168.1.20:36363", "Entered by hand · ..." when the server is at the address the user typed in, "Searching…" or
   "Not found"; a tap asked for the address in a pop-up, and since 2026-11-16 slides a field open in the row instead,
   with Connect and Cancel and a warning line when nothing answers, as on the desktop: `InlineValueEntryView`) and "Shizuku" (its state, for example "Not running"; a tap opens the
   Shizuku form). Both lines follow the live state (`SettingsViewModel`). **Since 2026-10-16** an "About" group under
   it has "Credits", which opens the credits page (`CreditsPage`): the works of others the app uses (Lucide,
   Shizuku API), each with its full licence text and a link to its website
   ([credit-third-party-licences.md](Backlog/credit-third-party-licences.md)).

## Decisions

- **Install/uninstall toggling lives on the phone** (2026-09-25, user) - see Scope.
- **Preview images are cached locally on the phone** (2026-09-25, user): downloaded once during sync via
  `GET /mods/{modId}/preview` and stored on the phone, so the mod list looks right offline. Stored as files
  on the phone's own storage (inside the mod's directory, see below), not as blobs in the SQLite cache (keeps the cache rows the
  same shape as the Api's - see [domain-model.md](domain-model.md)). Re-fetched when the mod changes.
- **The phone syncs every mod in full, file bytes included** (2026-09-25, user), so installing, switching and
  uninstalling all work with the Api unreachable. Installing is then a local file copy from the phone's own
  mod storage into the game via the Shizuku writer; only the sync itself needs the Api. "Default" needs no
  stored file: uninstall = delete, and the game auto-repairs to vanilla (requires the game itself to be able
  to download, i.e. internet, not the Api). Files are stored on the phone in the same per-mod directory layout as the
  Api's library (one directory per mod, the files at their game paths relative to `AssetBundles`, the preview next to
  them; see [api.md](api.md)), and checked against `ContentHash`, so a sync only downloads new or changed files.
- **Changes are tracked with a last-changed date and last-known file hashes** (2026-09-25, user): a mod
  changed on the phone is pushed to the Api, one changed on the Api is synced to the phone, and a bundle file
  swapped by hand in the phone's mod storage is caught by comparing its hash with the last-known one. The
  app can't edit mods itself yet. Conflicts go to the user (screen 7). See
  [domain-model.md](domain-model.md).
- **Storage limits and optimizations are deferred** (2026-09-25, user) - handle later.
- **Shizuku is only required when necessary** (2026-09-25, user): applying/removing a mod and scanning the
  game's files need it; browsing the catalog and syncing with the Api don't. The Shizuku form can therefore
  be dismissed. After Shizuku is fixed, the user presses the action again; nothing is retried automatically,
  so files are never written at a surprising moment.
- **Stale local files** (2026-09-25, user): when a mod is deleted or changed on the Api, the catalog change
  syncs, but the installed game files are left alone. The mod shows as "removed from library, still
  installed" (or similar) and the user decides whether to uninstall.
- **Broken install** is the state for a partially applied multi-file mod, with retry and revert (2026-09-25,
  user). **No longer applied** covers a game update replacing a mod's bundle, found by the file-ownership
  check at app start and after sync. Both are defined in [domain-model.md](domain-model.md).

## Open questions

- **Sync UX basics, when we get to them:** sync progress (per file and overall), resume after an interrupted
  sync (phone leaves Wi-Fi mid-download), and whether the very first sync should be an explicit user action
  rather than automatic. The size side (the test `AL Mods` directory is ~6.3 GB, free-space checks, where files
  live) is the deferred storage work above.
- The exact wording/labels of the conflict choices and of the "removed from library, still installed" state.
- The file-ownership check needs the file layer to expose ownership, which it doesn't yet (see
  `mod-detection-via-ownership` memory) - a prerequisite for the "No longer applied" state.
- Filter/search/grouping by character in the mod list - nice-to-have, not required for a first version.
- Any indicator that the catalog changed since last sync (a "what's new" badge) - not designed, low
  priority.

Related: [domain-model.md](domain-model.md), [mobile-api-contract.md](mobile-api-contract.md),
[use-cases-and-epics.md](use-cases-and-epics.md).
