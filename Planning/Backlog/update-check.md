# Update check ("a newer version is available")

- **Status:** Idea, needed before other people use the apps
- **Origin:** user, 2026-09-25
- **Related:** [version-match-check.md](version-match-check.md)

## What

All the apps (Api, DesktopApp, MobileApp) should be able to tell the user when a newer version exists, and maybe update
by themselves. The repo is public on GitHub.

## Proposal

The apps know the commit they were built from and compare it with the commit a moving tag (`release_stable`) points at
on GitHub; if they differ, they notify (or update).

**Only the Api talks to GitHub** (decided 2026-09-25): it checks periodically and remembers the answer, and the
DesktopApp and MobileApp ask the Api and compare with their own build commit.

## Open points

- Embed the commit id at build time.
- How an installed app gets the new build: GitHub Releases artifacts for the Api per OS, and the Android APK.
- Android cannot update itself silently: the user has to confirm the install (unless Shizuku installs it).
- Who moves the tag, and when.
