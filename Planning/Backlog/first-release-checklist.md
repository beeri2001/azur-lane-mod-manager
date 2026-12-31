# What is needed before a first release

- **Status:** Open (2026-11-29): a checklist; the decisions of 2026-11-29 are marked as decided
- **Origin:** user, 2026-11-16, after the release structure was built
- **Related:** [release-structure.md](release-structure.md) (the release tool and its open points),
  [readme-for-users.md](readme-for-users.md), [update-check.md](update-check.md),
  [version-match-check.md](version-match-check.md), [sync-checks-the-answer-first.md](sync-checks-the-answer-first.md)

## What

The release package is built and tested (see [release-structure.md](release-structure.md)), but the suite is not ready
to publish. This list collects what a first GitHub release still needs, from the backlog and the repository's state.

## The repository

- [x] **Make the repository public** (done 2026-12-20). While it was private, the mod server could not fetch the ship and character lists
  (the release could not import without copies of them), and the update check could not read the releases (GitHub
  answered 404, so the apps said "could not check").
- [x] **A licence for the project** (decided 2026-11-29): none. The repository keeps only the credited works' licences in
  `Docs/Credits/`.
- [x] **Which branch a release is built from** (decided 2026-12-20): `main`, for every release, also the test releases
  before a 1.0. `develop` is merged into `main` for each release, for the first time when the repository is made public.
  `main` stays the default branch.

## Versions

- [x] **Version numbers** (decided 2026-11-29): the GitHub releases will likely have one, and the Android app maybe
  too, but nothing in the suite depends on them: the update check and the version match check compare commits, and
  Android installs an APK with the same `ApplicationVersion` over the earlier one (it only refuses a lower one). Until
  then both apps keep `ApplicationDisplayVersion` 1.0 and `ApplicationVersion` 1.
- [x] **The zip's and the APK's names** (decided 2026-11-29): without a version; the mod server finds them through
  `release-files.json`.
- [ ] **The tag for a release.** GitHub creates every release on a tag, and the update check reads the commit that tag
  points at, so the release is tagged on the commit it was built from; the tag's name is free (`v0.1.0`). It is a normal
  release, not a pre-release, as GitHub's latest release skips those. To decide: who tags and publishes, and when (open
  point of the update check).

## Features

- [x] **Install or uninstall a group of mods at once** ([mod-groups.md](mod-groups.md)), for example the favourites
  (2026-12-09).

## The release itself

- [x] **Back up the release key** (done 2026-11-29): an APK signed with another key does not install over the earlier
  one.
- [ ] **Build the release** with `Scripts/publish-release.cs --version 1.0.0 --zip` from the release's commit, and test it once more
  from the zip on a clean machine (the Windows Sandbox): unzip, start the desktop launcher, import, sync to the Android
  app.
- [x] **Try the update on a test release** (decided 2026-12-20: in this repository, once it is public and before it is
  announced): the test releases 0.1.0 to 0.1.5 were published as normal releases (2026-12-20 to 2026-12-23), and the
  desktop app, the tray program and the Android app (on MuMu and on a real phone) updated from one to the next.
- [ ] **Publish the GitHub release** with the zip, the APK, the two Linux downloads and `release-files.json`: the mod
  server finds the files to update from through that list. The Linux downloads are tested before they are uploaded, ARM64
  on the Pi and x64 on an x64 Linux ([linux-release-self-update.md](../Tasks/linux-release-self-update.md)).
- [x] **Where the user edits the mod server's settings** (open point of the release structure): the tray's "Open
  settings file" opens the file next to the program, inside `Api\`, and an update carries that file over into the new
  `Api\` ([self-update.md](self-update.md)).

## The texts for users

- [x] **The root README's download section** (done 2026-12-21): it links straight to the latest release's zip and APK,
  and to the releases page for older versions.
- [x] **The getting-started guide** (done 2026-12-20): it says to unzip the release and start
  `AzurLaneModManager - Desktop.exe`, that `ApiData\` keeps the mod library, and how to answer Windows Firewall's
  question.
- [x] **Windows' warning for an unsigned program** (decided 2026-12-20): the launchers and programs stay unsigned, as
  signing alone does not remove the warning: Windows also shows it for a publisher it does not know yet. The guide says
  how to start the app anyway.
- [ ] **Installing the release APK over a debug build** needs the debug app removed first (another key). This only
  concerns testers who had a debug build, not users.

## Look at again at the first release

- [x] **The sync checks the answer first** ([sync-checks-the-answer-first.md](sync-checks-the-answer-first.md)):
  done 2026-11-30, an invalid mod is skipped and the others sync.
- [ ] **A Linux version of the mod server** in the release, and the Pi test ([pi-linux-test.md](pi-linux-test.md)):
  released with 0.1.5 (2026-12-23); the first update from that release to a newer one is left.
- [x] **The Windows programs hand over to their launcher when an update was cut off**
  ([windows-programs-started-without-their-launcher.md](windows-programs-started-without-their-launcher.md)):
  done 2026-12-31, also for a taskbar pin made from the desktop app.
