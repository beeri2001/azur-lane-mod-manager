# Credit the third-party work the apps use

- **Status:** To do, before the apps are shared with others
- **Origin:** user, 2026-10-08 (choosing Lucide as the icon set)
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md), [readme-for-users.md](readme-for-users.md), [update-check.md](update-check.md)

## What

The apps use work by others under licences that ask for a credit: the copyright and licence text has to come with the
apps. Make sure every one of them is credited.

- **Lucide** icons, version 1.53.0 (ISC licence), chosen 2026-10-08 as the icon set of both apps for the UI redesign. The
  icon font and its whole licence file are in `Shared/AzurLaneModManager.Ui/Resources/Fonts/` (`lucide.ttf`,
  `lucide-LICENSE.txt`). Some of its icons (chevron-down, check, x, search, server, download and others) come from the
  **Feather** project, under the MIT licence (Cole Bemis); that part is in the same licence file and needs crediting too.
- **Shizuku**'s libraries (`AzurLaneModManager.MobileApp.ShizukuAccess` binds them), and the NuGet packages the apps ship
  with (MAUI, EF Core, SQLite and the rest): check each licence and what it asks for.

## Open points

- Where the credits show: an "About / licences" screen in the apps, a file in the repository, the README for users, or
  more than one of these.
- Whether a list of licences can be generated from the NuGet packages instead of kept by hand.
