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

Every text is checked against these, also the texts already changed before.

1. No "the" (nor "a", "this") where the text reads well without it: "Opening the mod library" becomes "Open mod library".
2. Short is good: say what happens, not how ("Syncing mods", not "Syncing to the mod server").
3. "Mod server", never "Api" or "server" alone.
4. "Directory", never "folder" (for now).
5. "Tap" in the mobile app, "click" in the desktop app.
6. "Device" for the device the app runs on, in both apps ("Could not save on this device").
7. Sentence case: only the first word and names (Azur Lane, Shizuku) start with a capital.
8. A label (a title, state, hint, button, chip or list line) has no full stop; prose (a dialog's message, the
   explanation under a setting) ends every sentence with one, also when it is one sentence.
9. A state that is still going on ends in "…" ("Syncing…").
10. " · " joins the parts of a line, the same everywhere: a state and what to do about it ("Sync failed · tap to
    retry"), a mod's files, a warning.
11. Counts use singular and plural ("1 mod", "2 mods").
12. A failure says what to do next when the user can do something ("· update the app"); otherwise only what failed.
13. No code names, exception messages or file names the user never sees.
14. A button is a verb, one or two words where possible ("Save", "Open Azur Lane"). The names of the commands are
    written the same way, so a failure reads "Open mod library failed".

## Done

- **First pass (2026-11-09):** every text in `DisplayedTexts` checked against the rules and changed where it broke one,
  also those written earlier. The command names are now written as commands ("Save mod details"), so a failure reads
  "Save mod details failed". A failed sync whose reason already says what to do (versions differ: update the apps)
  no longer adds "tap to retry".

## Open

- Check each screen in the apps, both apps, as the texts read there; the home page of the mobile app is seen.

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
