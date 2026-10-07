# A root README for users

- **Status:** Idea, no priority
- **Origin:** user, 2026-10-07
- **Related:** [clean-up-the-repository-root.md](clean-up-the-repository-root.md), [update-check.md](update-check.md)

## What

The root `README.md` is what GitHub shows on the repository's page. Today it is a title and the solution layout, which
is for developers.

- Move the solution layout into its own Markdown file (for developers), and link to it from the README.
- Rewrite the README for people who want to use the apps: an overview of what the suite does (the Api, the MobileApp,
  the DesktopApp), examples, screenshots of it in use, how to get started, and where to find more. That is the usual
  shape of a README on GitHub.
- Once there are releases, people download the latest release instead of building the solution. The README (or a
  separate "getting started" file it links to) then walks them through the setup: running the Api, installing the
  MobileApp, Shizuku, finding the Api on the network.
