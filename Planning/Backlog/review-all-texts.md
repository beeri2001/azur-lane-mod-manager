# Review every text shown in the app

- **Status:** To do: the mobile app once all its UI is done (user, 2026-10-13: "After all mobile UI is done"); the
  desktop app later, the same way, once its UI is built (user, 2026-10-15). Not done in the mobile UI redesign.
- **Origin:** user, 2026-09-25
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md)

## What

Go through all texts the user can see (chips, buttons, popups, empty states, error and status messages, hints such as
"Search mods", sync and failure messages, the Shizuku form) and check them: wording, consistency, spelling, tone, and that
a message tells the user what to do next.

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
