# Main form / general UI redesign

- **Status:** Done: designed 2026-10-08 (mockups agreed with the user; the mod details page 2026-10-09), the mobile app's part built on `feature/mobile-ui-redesign` and done 2026-10-13. What was left became items of their own: the preview position editor in the desktop app ([preview-image-display-settings.md](preview-image-display-settings.md), done 2026-10-20) and the text review ([review-all-texts.md](review-all-texts.md), open)
- **Origin:** user, 2026-09-25
- **Related:** [shizuku-form-opening-redesign.md](shizuku-form-opening-redesign.md), [open-azur-lane-button.md](open-azur-lane-button.md), [central-progress-service.md](central-progress-service.md), [review-all-texts.md](review-all-texts.md), [empty-library-during-first-sync.md](empty-library-during-first-sync.md), [mod-card-size-setting.md](mod-card-size-setting.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

Redesign the home page and the look of the app in general.

- The Shizuku and mod-server status chips ("clips") need a better design.
- The sync result and its progress should come from the central progress-reporting service
  ([central-progress-service.md](central-progress-service.md)) and not from the text the sync service builds itself
  ("Library: Syncing... 92 of 218 files").

## Design (user, 2026-10-08)

Agreed on mockups; prototyped in XAML before it is settled, and checked in phone portrait (9:19.5), phone landscape
(19.5:9) and MuMu landscape. The desktop app is landscape only.

- **The home page stays** as the first screen, under the default navigation bar like every page, with a gear button for
  the settings. Below it two small clickable status cards side by side: Shizuku and the mod server (Api). Under those,
  one card across their width for the library sync. Then the "Mod library" button as a large tile ("N mods · M
  installed") and an "Open Azur Lane" button, shown disabled with "Azur Lane is not installed" when the game is missing.
- **Status cards:** a title, the state and one hint line. Tapping a card does what today's chip does (the Shizuku form,
  searching for the Api, a sync, also when the last sync succeeded), and the card itself shows that its operation is in
  progress, so a sync that then fails was visibly attempted. Later idea: ask the Api whether there are new changes and
  show that on the sync card.
- **No borders** anywhere: surfaces are told apart by their fill.
- **Portrait:** everything in one column, the library tile and the game button at the bottom.
- **Landscape:** two columns. Left: the status cards, only as tall as they need to be, the sync card right below them and
  empty space under it. Right: the library tile and the game button.
- **Colours:** a status card has a coloured dot (and a tinted fill when it needs attention) with the colours of
  `AppPalette`.
- **Progress** is not shown on any page: it goes to one generic floating progress window (below), in the mobile app and
  the desktop app alike.
- **Settings:** two sections. Appearance: the theme and the card size ([mod-card-size-setting.md](mod-card-size-setting.md)),
  whose preview shows placeholder-coloured cards, never real mods. Connections: the server address (today's prompt, with
  the current address under it) and Shizuku (opens the Shizuku form, with its state under it).
- **Icons:** the Lucide icon set (ISC licence) as an icon font in the Ui project, for both apps; credited, see
  [credit-third-party-licences.md](credit-third-party-licences.md).
- **Texts:** English constant strings in code, but gathered in a new shared project, `Shared/AzurLaneModManager.DisplayedTexts`,
  for all displayed texts, which the desktop app can use too. All texts are reviewed once every screen is done ([review-all-texts.md](review-all-texts.md)).
  Done 2026-10-09: one partial class, `DisplayableText`, with a nested class per screen; every existing text moved into it.
- **Order:** the progress window first, then the home page, the Shizuku form, the settings and the card size, then the mod
  details page (below, designed 2026-10-09; until the editor exists its background is centred); the preview position
  editor and the card crop come last.
- **Mod cards:** keep what they show today; only their preview area gets a fixed aspect ratio (see
  [preview-image-display-settings.md](preview-image-display-settings.md)).

### The mod details page (user, 2026-10-09)

Opened from a mod's card; mocked up in phone portrait, with an install problem, and in MuMu landscape.

- **The preview is the background of the whole page**, filling the screen. It darkens where the text sits, so the text
  stays readable; the cards on top are slightly see-through. Portrait: the top part shows the image clearly, the name and
  the cards start below it. Landscape: the image shows on the left, with the name, the state and the button in its
  bottom-left corner, and the cards sit on the darkened right side.
- Only a back button over the image, no page title.
- The name, then one line with the ship or character, the type and subtype, and the number of files.
- The state as a bar with a coloured dot (like the home page's cards), with an **Install** or **Uninstall** button next to
  it: the page can install and uninstall a mod on purpose, next to tapping its card.
- An install problem (for example a mod that replaces the same files as an installed one) shows as a tinted card with a
  warning icon, the text, and its action inside it: **Replace and install**.
- An "About" card with the description, then one card with the authors, the tags as chips, and the files: collapsed to
  "N game files", tap to show the list of game files.

### The home page as built (2026-10-13)

- The status cards are one `StatusCard` view model each (title, state, hint, colour, attention tint, tap command); the
  page's two panels are placed by its code-behind per orientation, at most 520 wide in portrait and 960 in landscape.
- The sync card's hint says what the last sync did ("36 mods · 5 files downloaded", "36 mods · no changes"). Until
  the app has synced since it started, the card says when the last sync was ("Last synced", "Today 09:41" or
  "18 Dec 09:41"; `Setting.LastSyncTime`, since 2026-12-20).
- "Server address" moved to the settings page (under "Connections", see below); "Shizuku settings" is gone from the home page, since the Shizuku card opens the form.
- The Shizuku form no longer opens at startup (2026-10-13): it opens from the Shizuku card, from the settings, and when
  an install or uninstall cannot reach the game's files, see
  [shizuku-form-opening-redesign.md](shizuku-form-opening-redesign.md).

### The settings page as built (2026-10-13)

- Two sections, "Appearance" and "Connections", with small upper-case headers over cards.
- The theme is three choices next to each other in one card (`ChoiceView`, one per `FilterChip`); the line that
  explained the choices is gone. The card size has its own card under it, with a preview
  ([mod-card-size-setting.md](mod-card-size-setting.md), built in the step after).
- "Connections" is one card with two rows and a thin line between them (the mockup's; the only line in the app,
  `AppPalette.Surface.Divider`): "Mod server address" with where the server is under it, and "Shizuku" with its state.
  The server counts as "Entered by hand" when it is at the address the user typed in, however the search reached it;
  the discovery service does not say which way it found the server.
- The short Shizuku state texts ("Ready", "Not running", ...) are shared by the home page's card and this page:
  `DisplayableText.Shizuku.State...`, through `ShizukuStateExtensions.ToLabel`.
- The icon constants in `AppIcons` are written as escape codes (`""`), so they read the same in every editor.
- Checked on MuMu in portrait, light and dark: the theme choices, the server line (searching, found automatically,
  entered by hand) and the Shizuku line. Not checked: landscape, the phone.

### The mod details page as built (2026-10-13)

- The page has no navigation bar: it opens as a modal page, over the whole window (changed the same evening). As a
  page in the navigation that hid the bar, everything shifted while it opened and closed, because the bar was removed
  and put back during the slide (user). It slides up from the bottom now, and the strip with the clock takes the
  page's dark colour; the page makes the clock and the icons in it light, on the modal's own window, so the setting is
  gone when the page closes (Android 11 and later).
- **The clock and the status bar icons are light on every page** (user, the same evening: the navigation bar is dark
  in both themes, and they were dark on it). `MainActivity` sets it once for the app's window; it stays through a
  change of theme. A modal page has a window of its own: the Shizuku form, which is light, keeps the dark clock
  Android gives it.
- The preview fills it in portrait (`AspectFill`, centred; a zoom per mod comes with the preview editor), over the same
  quiet grey as on the card where the image is see-through; a mod without a preview shows its placeholder colour. A
  round back button lies over the image.
- **It looks the same in the light and the dark theme:** the image is darkened where the text sits, and the text and
  the see-through cards are made for that (`AppPalette.Details`).
- The head (`ModDetailsHeaderView`: name, the line "ship · type, subtype · N files", the state bar with a coloured dot,
  and the **Install** / **Uninstall** button) and the cards (`ModDetailsInfoView`: the problem card, "About", and one
  card with the authors, the tags as chips and the files) are two views, shown in two arrangements; the page's
  code-behind shows the one that fits the orientation.
- **Portrait:** at least the top 35% of the page stays free for the image, and the head and the cards sit at the bottom
  of the page; more of them than fit scroll. The darkening is behind them and moves with them, so the image is clear
  above the head however many cards there are (the mockup's darkening was at a fixed height).
- **Landscape:** the image is always as tall as the page, in a band from 10% to 66% of the page's width, left of the
  cards; its left and right edge fade into the dark page over a narrow strip (user, 2026-10-13; the mockup had the
  image across the page). An upright image is shown whole, in a frame as wide as its shape makes it at that height, in
  the middle of the band. An image too wide for the band (wider than tall, like "Amagi (CV) Throne of Fallen Petals")
  fills the band and loses its sides; shown whole it left empty space above and below. The page reads the image's shape
  from the file's header for this (`ModDetailsPage.ReadWidthPerHeight`). How it got there: covering the whole width
  enlarged an upright image so much that only a strip of it showed; covering the band still cut the top and the
  bottom off, a little on MuMu and the head and the feet on the phone, whose screen is much flatter. A mod without a
  preview fills the band with its placeholder colour. The head is in the bottom-left corner, in a column 55% of the
  page wide, partly over the image; the cards are on the dark right in the other 45%, centred, and scroll on their
  own.
- The page's own background is dark as well, so the strips a phone keeps free beside the content in landscape (for
  the camera cutout) are not white. The system's button bar keeps its own colour, see "Open" below. Why the content
  did not reach those strips was found later the same day (the page template's grid kept it out; see
  [library-header-height.md](library-header-height.md)); the image could now run under them.
- **Install and uninstall on purpose:** the button swaps the mod between installed and not installed, like a tap on
  its card, and what stops it shows on this page. It is left out while the page offers "Replace ... and install",
  and cannot be pressed while the mod is being installed or uninstalled or while Azur Lane is not installed.
- **The problem card** is tinted, with a warning icon, the text, and the replace button inside it. After a replace the
  page stays open and shows the new state (before, it closed).
- **Files:** the row says "N game files"; a tap shows the list under it.
- `ModInstallActions` (new) holds what a card tap and this page's buttons both do: the checks before an install, the
  install or uninstall, the text for what stopped it, and opening the Shizuku form when the game's files cannot be
  reached. `ModListViewModel` and `ModDetailsViewModel` no longer do any of that themselves.
- The list of game files is in the same size as the other values and a lighter grey (user, 2026-10-13: the small grey
  text was unclear).
- Checked on MuMu in portrait: a mod with a preview and one without, the file list, the tags, install and uninstall
  from the page, and the replace card with two mods that use the same file. In landscape: the layout and the file
  list, with an upright preview and a wide one. On the phone (2026-10-13): in portrait an upright preview and a wide
  one, the back button clear of the status bar, and Install with Shizuku stopped opening the Shizuku form; in
  landscape the user looked at it and found it good. Not checked: a mod without a preview in landscape, and the light
  theme.
- **Open:** the system's button bar stays light next to the dark page (at the bottom in portrait, on the right in
  landscape). Its colour is the app's, not a page's; making it follow this page is its own small change.

### The floating progress window

- One shared component that shows whatever the central progress service reports; it knows nothing about syncing or
  installing, and no page handles progress itself.
- A floating card: across the bottom in portrait, about 340 wide in the bottom-right corner in landscape. A slim header
  row with the title "Progress" and a down-arrow to minimise (the title was dropped at first and brought back,
  2026-10-09). One entry per job: its title on one line, cut off with "…" ("Installing" or "Uninstalling" with the
  mod's name), a bar, and a count when the app's texts give one for that kind of job (the sync, installing and
  uninstalling count files, the check of the installed mods counts mods; without a count only the bar shows). Under the
  bar, the mockup's detail line says what the job works on right now (since 2026-10-15, see
  [progress-step-details.md](progress-step-details.md)). It grows with
  the number of jobs up to about 35% of the screen height in both orientations (50% in landscape was too tall,
  2026-10-09), then its list scrolls.
- It appears by itself when a job starts. Minimised, it is a small pill in the bottom-right corner with the title "Progress"
  and one small bar per job, no other details, at a fixed width so it does not narrow when its last bar leaves; its bars
  grow in and shrink out like the window's entries. A new job does not open a minimised window.
- A finished job shows green for a moment and then disappears. The window does not know whether a job succeeded: the
  screen that started it reports the result (for now).
- Pages are not changed to make room for the window; the user minimises it.
- Animated, as tried in the proof of concept (see [ui-appear-animations.md](ui-appear-animations.md)): the window and
  the pill slide up from below the edge of the page and back down, without fading (a see-through window lets its
  shadow tint its fill); switching between them, the open one slides out first and only then the other slides in, bars glide to a new value, and a job's entry grows from no height to its full height when it is
  added and shrinks back to nothing when it leaves. Slower than snappy, but not slow: about 600 ms for entries and bars; the
  window and the pill slide in about 300 ms (450 ms felt slow on the device, 2026-10-09). Linear easing for now.
- Proven to work in a proof of concept (the branch `temp/progress-window-poc`, never merged and deleted on 2026-10-13, now that the real window is built): a page template in the shared styles
  lays the window over every page, and all pages show one shared view model.
- Built 2026-10-09 in its own project, `Shared/AzurLaneModManager.Progress.Ui`: the page template is in its
  `ProgressWindowResources`, which the shared page style uses by key, so only an app that merges those resources (the
  mobile app) shows the window. The app gives the texts per kind of job (`IProgressTexts`). A temporary "Test: start a progress job" button on the home page started made-up jobs while the window was built; it was removed on 2026-10-13, before the merge.
- Checked on devices (2026-10-13): MuMu and the phone, each in portrait and landscape, and the dark theme on MuMu;
  installs, an uninstall and a sync show their names and counts. In the phone's landscape the list shows just under
  three jobs before it scrolls. The window covers the bottom of a page while it is open, as decided.
