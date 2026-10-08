# Main form / general UI redesign

- **Status:** Designed (2026-10-08, mockups agreed with the user); being prototyped on `prototype/mobile-ui-redesign`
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

- **The home page stays** as the first screen. A title with a gear button for the settings in the top bar. Below it two
  small clickable status cards side by side: Shizuku and the mod server (Api). Under those, one card across their width for
  the library sync. Then the "Mod library" button as a large tile and an "Open Azur Lane" button. Tapping a status card
  does what today's chip does (the Shizuku form, searching for the Api, a sync).
- **Portrait:** everything in one column, the library tile and the game button at the bottom.
- **Landscape:** two columns. Left: the status cards, only as tall as they need to be, the sync card right below them and
  empty space under it. Right: the library tile and the game button.
- **Colours:** a status card has a coloured dot (and a tinted fill when it needs attention) with the colours of
  `AppPalette`.
- **Progress** is not shown on any page: it goes to one generic floating progress window (below), in the mobile app and
  the desktop app alike.
- **Settings:** the server address and the Shizuku settings move from the home page into the settings screen, next to
  the theme and the card size ([mod-card-size-setting.md](mod-card-size-setting.md)).
- **Mod cards:** keep what they show today; only their preview area gets a fixed aspect ratio (see
  [preview-image-display-settings.md](preview-image-display-settings.md)).

### The floating progress window

- One shared component that shows whatever the central progress service reports; it knows nothing about syncing or
  installing, and no page handles progress itself.
- A floating card: across the bottom in portrait, about 340 wide in the bottom-right corner in landscape. One entry per
  job: its title, a bar, a count ("92 of 218 files") and the current step. It grows with the number of jobs up to about
  half the screen height (portrait) or two thirds (landscape), then its list scrolls.
- It appears by itself when a job starts and can be minimised to a small pill (the job count, or the progress of a single
  job).
- A job that finishes without a problem disappears after a few seconds; one that fails stays, with what went wrong and a
  "Try again" and "Dismiss" button, until it is dismissed.
