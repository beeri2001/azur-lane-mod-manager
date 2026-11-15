# Review every text shown in the app

- **Status:** In progress: rules set and applied to every text in a first pass (2026-11-09); each screen is still to be
  checked in the apps, as the texts read differently there.
- **Origin:** user, 2026-09-25
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md)

## What

Go through all texts the user can see (chips, buttons, popups, empty states, error and status messages, hints such as
"Search mods", sync and failure messages, the Shizuku form) and check them: wording, consistency, spelling, tone, and that
a message tells the user what to do next.

## Rules (user, 2026-11-09)

Every text is checked against the rules in [../writing-rules.md](../writing-rules.md) ("Every text" and "App texts"),
also the texts already changed before.

## Done

- **First pass (2026-11-09):** every text in `DisplayedTexts` checked against the rules and changed where it broke one,
  also those written earlier. The command names are now written as commands ("Save mod details"), so a failure reads
  "Save mod details failed". A failed sync whose reason already says what to do (versions differ: update the apps)
  no longer adds "tap to retry".
- **Second pass (2026-11-14):** every text checked where it is shown (which app, screen and kind of text), against the
  app-text rules and the Markdown rules that carry over (now app-text rules 8 to 11), and every claim against the code.
  - Claims corrected: a conflict no longer says installing uninstalls the other mod (only "Replace … and install"
    does); a mod whose files in the game changed is "No longer installed", as the app cannot tell a game update
    from a change by hand (user), and an installed mod whose files changed since is "Update available", next to its
    "Update" button (user); leftover directories come from a cut-short
    import or delete, not an upload; "Could not reach GitHub" is now "Mod server or GitHub not reachable"; Shizuku's
    texts name Azur Lane Mod Manager and that it also checks whether Azur Lane is running.
  - Both apps show the names of a mod's type and subtype ("Skin, Live2D"), not the stored codes: `ModCategoryNamer`
    moved to the shared `Ui` project and is used by the cards, the filters and the details.
  - Terms (user): "import" wherever the user acts, "upload" only for unfinished uploads; "game files" in general,
    "bundle" for one file; the tick box stays "Approved", the review's states are "To check" and "To fix".
  - Phone became "device" or "the Android app"; sentences joined with semicolons were split; texts that name a field
    or button now use the name the page shows ("Subtype", "Additional files", "Import again"); command names read as
    commands ("Open mod failed", not "Click mod failed").

- **The import review's problems (2026-11-14, user):** one line each, what must be fixed first, then what the mod
  is to be checked for, and one "Tick 'Approved' to import it this way." at the end instead of one per reason; a count
  of none ("0 files changed") is left out.

## Open

- Look at each screen in the running apps, both apps, as the texts read there; the second pass read them in the code.
- `PreviewEditor.DetailsHint` says zoom "is mostly for the sideways view": check what the zoom affects and say it.
- The mod server's catalog failures say "Its tray icon or window says why": keep "or window" only if a mod server
  started without the tray shows one.

## Notes

Best done together with [main-form-ui-redesign.md](main-form-ui-redesign.md).

Since 2026-10-09 every text the apps show is in one place: `DisplayableText` in `Shared/AzurLaneModManager.DisplayedTexts`,
English constants (and methods for texts with values in them), one nested class per screen; a resource file for
translation can still replace it later. Moved as they were, so the review still has to look at them. Found while moving:

- The home page's Shizuku chip showed the state's code name ("Shizuku: NotRunning"), not words. Gone since the home
  page was rebuilt (2026-10-13): its status cards have their own texts for every state, written while building and
  still to be reviewed ("Game files writable", "Looking on this network", "Fetching the latest mods", ...).
- The library's filter buttons and the card's details button use the letters "v" and "i" as icons; the Lucide icons
  (`AppIcons`) can replace them.
