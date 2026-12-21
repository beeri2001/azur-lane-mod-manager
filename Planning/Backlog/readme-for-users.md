# A root README for users

- **Status:** Done (2026-12-21): the root README for users with screenshots, `Docs/getting-started.md`, and the
  download section with links to the latest release's files
- **Origin:** user, 2026-10-07
- **Related:** [clean-up-the-repository-root.md](clean-up-the-repository-root.md), [update-check.md](update-check.md)

## What

The root `README.md` is what GitHub shows on the repository's page. Today it is a title and a link to the solution layout,
which is for developers and is in [AzurLaneModManager/README.md](../../AzurLaneModManager/README.md).

- Rewrite the README for people who want to use the apps: an overview of what the suite does (the Api, the MobileApp,
  the DesktopApp), examples, screenshots of it in use, how to get started, and where to find more. That is the usual
  shape of a README on GitHub.
- Once there are releases, people download the latest release instead of building the solution. The README (or a
  separate "getting started" file it links to) then walks them through the setup: running the Api, installing the
  MobileApp, Shizuku, finding the Api on the network.
- Look at how best to link to the other Markdown files; the way it is done now is probably not the best (user, 2026-11-05).

## Done (2026-11-11)

- The root `README.md` is for users, shaped like the front pages of well-known open-source apps: one sentence, how it
  works, features, requirements, download, three steps to start, credits, and one line for developers. The technical
  side stays out of it: the full setup is in [../../Docs/getting-started.md](../../Docs/getting-started.md), the
  solution in [../../AzurLaneModManager/README.md](../../AzurLaneModManager/README.md).
- The rules for these texts, their links, images and screenshots are in [../writing-rules.md](../writing-rules.md)
  ("Markdown files").

- Screenshots in `Docs/Resources/Images/`: the mod library in both apps, the import review and the Android app's home page,
  showing only the game's own art.

## Open

Nothing. The download section links to `releases/latest/download/<file>`, so it stays right for every release as long as
the file names stay the same (the mod server relies on them too, see [self-update.md](self-update.md)).
