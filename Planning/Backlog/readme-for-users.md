# A root README for users

- **Status:** Idea, no priority; the solution layout is moved (2026-11-05), the rewrite is open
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
