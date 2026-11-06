# Skip a newer version

- **Status:** Done (2026-10-28): a "Skip this version" switch in both apps' settings, kept per app
- **Origin:** user, 2026-10-22, while deciding how the apps show a newer version
- **Related:** [update-check.md](update-check.md), [version-match-check.md](version-match-check.md)

## What

Staying on an older version is the user's choice, so a newer version is shown as news (a light blue mod server card
with "Newer version available"), never as a warning. A user who does not want that version should be able to say so:
a setting next to the Updates row skips the version that is available now, and the cards then stop showing it.

## Decided (user, 2026-10-22)

- The choice is per version: skipping v1.2 hides v1.2 only, and the next release shows again.
- It is a toggle in the settings, in both apps.

## Decided (user, 2026-10-28)

- **Kept per app**, in each app's own settings store: skipping on the PC does not skip on the phone.
- **What a skipped version shows:** the mod server card says only "Connected"; the Updates row (and the desktop app's
  Updates card on the home page) says "v1.2 skipped" in a neutral colour, and still opens the release's page.
- **The toggle** is a "Skip this version" switch under the Updates row, shown only while a newer version is found.

## Done

- `Setting.SkippedVersion` keeps the skipped release's tag. `UpdateCheckService` calls a newer release with that tag
  `UpdateState.SkippedVersion` instead of `NewerVersion`, and `SetVersionSkipped` saves the choice and tells the apps
  at once; it does nothing while no newer version is found.
- `UpdateCardViewModel` shows the skipped state and the switch (`CanSkipVersion`, `IsVersionSkipped`,
  `ToggleSkipVersionCommand`); the mod server cards only react to `NewerVersion`, so they need no change.
- Not seen in the apps yet: the repository is private and has no release, so no app finds a newer version.
