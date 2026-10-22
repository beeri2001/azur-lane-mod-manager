# Skip a newer version

- **Status:** To do
- **Origin:** user, 2026-10-22, while deciding how the apps show a newer version
- **Related:** [update-check.md](update-check.md), [version-match-check.md](version-match-check.md)

## What

Staying on an older version is the user's choice, so a newer version is shown as news (a light blue mod server card
with "Newer version available"), never as a warning. A user who does not want that version should be able to say so:
a setting next to the Updates row skips the version that is available now, and the cards then stop showing it.

## Decided (user, 2026-10-22)

- The choice is per version: skipping v1.2 hides v1.2 only, and the next release shows again.
- It is a toggle in the settings, in both apps.

## Open points

- Where the skipped version is kept: per app (each app has its own settings store), or once on the mod server for every
  app that uses it.
- What the Updates row says for a skipped version (for example "v1.2 skipped"), and whether the desktop app's Updates
  card on the home page hides it too.
