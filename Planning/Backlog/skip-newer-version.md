# Skip a newer version

- **Status:** Removed (2026-11-06): updating is now recommended, see
  [fetched-resources-and-older-versions.md](fetched-resources-and-older-versions.md)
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

## Done (2026-10-28)

- `Setting.SkippedVersion` kept the skipped release's tag. `UpdateCheckService` called a newer release with that tag
  `UpdateState.SkippedVersion` instead of `NewerVersion`, and `SetVersionSkipped` saved the choice and told the apps
  at once; it did nothing while no newer version was found.
- `UpdateCardViewModel` showed the skipped state and the switch; the mod server cards only reacted to `NewerVersion`.
- Not seen in the apps: the repository was private and had no release, so no app found a newer version.

## Removed (user, 2026-11-06)

Every installed Api fetches the newest files in `FetchableResources/`, and only an up-to-date one is sure to read them.
So updating is recommended, not a choice to hide: the setting, `Setting.SkippedVersion`, `UpdateState.SkippedVersion`
and `SetVersionSkipped` are gone. A tag saved under the setting's old name stays unused in the app's preferences.
