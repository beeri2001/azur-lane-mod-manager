# Update check ("a newer version is available")

- **Status:** Done (2026-10-21): the notice and a link to the release; updating itself is [self-update.md](self-update.md)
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

## Decided (user, 2026-10-21)

- The Api leads: it gets a `latest-version` route, which asks GitHub for the latest release, or takes it from its
  cache. The Api and the apps each compare their own build with it, and the apps tell the user.
- A build is outdated when GitHub has a newer release than it, by the commits: GitHub's own comparison of the build's
  commit with the release's commit, so a development build newer than the release is not called outdated.
- Every version of the apps only talks to an Api of its own version ([version-match-check.md](version-match-check.md)),
  and nothing updates by itself. Later, an update would be: the app asks the Api to update itself, and updates itself.
  So the routes an update needs stay the same in every version.
- The repository is private for now: no token, so the check says it could not read the releases until it is public.
- The apps show it: the desktop app on a fourth home card and in Settings > About, the phone in Settings > About, and
  both on their mod server card; with a link to the release's page.
- A newer version is not a problem (2026-10-22): the user may stay on the older one. So it is light blue (the palette's
  `Status.Available`), never orange or red: the mod server card says "Connected" with "Newer version available", and a
  tap or click on it opens the settings, scrolled to the Updates row (`UpdateCardViewModel.RequestShow`, which the
  settings page takes when it appears, or at once when it shows already). A setting to skip one version is
  [skip-newer-version.md](skip-newer-version.md) (done 2026-10-28).
- **Changed 2026-11-06** ([fetched-resources-and-older-versions.md](fetched-resources-and-older-versions.md)): updating
  is recommended, as only an up-to-date Api can read the newest fetched files. A newer version is orange
  (`Status.Warning`): "Update to v1.2 recommended" on the update card, "Update recommended" on the mod server card. The
  setting to skip a version is removed.
- **Changed 2026-11-29** (with the self-update): shorter texts, still orange. The update card says "Available · View
  release" (the same hint on both apps), the mod server card "Update available".

## Done

- **The contract** (`ApiContract.Updates`): `GET /latest-version?commit=…` (`GetLatestVersionRequest`) answers a
  `LatestVersion`: how the look for the release went (`ReleaseLookup`: found, no release, unreachable), the release
  (`ReleaseInfo`: tag, name, commit, page, when it was published), and how the Api's build and the asked commit compare
  with it (`BuildFreshness`: up to date, outdated, unknown). With `GET /` and `GET /version` it is the part that stays
  the same in every version: it is only ever added to.
- **The Api** (`Api/Updates`): `GitHubReleaseClient` asks GitHub's REST API without a token for the latest release,
  the commit its tag points at, and the comparison of a build's commit with it ("ahead" is outdated, "identical" and
  "behind" up to date, "diverged" unknown). `LatestVersionService` keeps the release for six hours (an answer GitHub
  could not give, a quarter of an hour) and each comparison GitHub gave for as long as the Api runs (a refused one, a
  rate limit or a commit not pushed yet, is asked again); it only asks while someone
  asks it, and only sends a plain hexadecimal commit on to GitHub. The "Updates" settings set the repository ("none"
  checks nothing) and the interval. The tests never reach GitHub: `ApiTestHost` gives the Api a GitHub client that
  cannot.
- **The apps** (`AzurLaneModManager.Updates`, a shared project): `UpdateCheckService` asks the mod server each time it
  is found, with the app's own commit, and publishes `UpdateStatusChanged` (`UpdateState`: not checked, checking, up to
  date, newer version, no release, could not check, not comparable), with whether the Api can no longer read the ship
  list (`UpdateStatus.IsShipListTooNew`). `UpdateCardViewModel` (in `Ui`) shows it as a status card; a click or tap
  opens the release's page with the system's browser, or asks again when there is none.
- Checked against GitHub itself (2026-10-21): the private repository answers 404 (so "could not check"), and a public
  repository's release, tag commit and comparison read as expected.

- **A mod server of another version** (2026-11-17, [version-mismatch-card-opens-updates.md](version-mismatch-card-opens-updates.md)):
  the search ends as `ApiDiscoveryState.OtherVersion` with no Api to use, but keeps the one that answered as its
  `AnsweringApi` (the first of another build in that search), and the update check asks it: its route stays the same in
  every version. So the Updates row can say a newer version is out while the app and the mod server differ.
- **Asked again while the app runs** (2026-12-20): an app that stayed open did not notice a new release until it was
  restarted or its Updates row was clicked. `VersionRecheckService` now asks the mod server again when the desktop app's
  home page or settings open or its window comes to the front, and when the Android app's main page or settings open or
  it comes back from another app. It asks for the mod server's build ([version-match-check.md](version-match-check.md))
  and the latest release (`UpdateCheckService.RecheckAsync`), which publishes only a different answer, so the cards keep
  their text meanwhile. A mod server that does not answer is not lost by it, and what it said last stays: a phone's
  Wi-Fi may not be back yet. A release can still be missed for up to six hours, as long as the mod server keeps its
  answer.

## Open points

- Who moves the release, and when.
