# Support or detect other Azur Lane clients (JP, CN, ...)

- **Status:** Idea, not planned; depends on demand
- **Origin:** user, 2026-09-26 (while designing [validate-azur-lane-is-installed.md](validate-azur-lane-is-installed.md))
- **Related:** [validate-azur-lane-is-installed.md](validate-azur-lane-is-installed.md), [open-azur-lane-button.md](open-azur-lane-button.md)

## What

Only the EN/Global client (`AzurLaneGame.PackageName`, `com.YoStarEN.AzurLane`) is supported. Someone who has only another
region's client installed gets the same "Azur Lane (EN) is not installed" message as someone with no game at all.

## Possible steps (none started)

- Detect other Azur Lane clients through the package manager and say so ("another Azur Lane client is installed, only EN is
  supported"), instead of the plain "not installed" message. Needs the other clients' package names and a manifest
  `<queries>` entry for each.
- Support more clients for real: a chosen package name instead of the constant, the data directory per client, and checking that
  the mod bundles are valid for that client. That is a much larger step.

Decide when someone asks for it.
