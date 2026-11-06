# Credit the third-party work the apps use

- **Status:** Done (2026-10-16 for the mobile app, 2026-10-17 for the desktop app): a credits screen opened from each
  app's settings, with only the works that app uses, and `Docs/Credits/`
- **Origin:** user, 2026-10-08 (choosing Lucide as the icon set)
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md), [readme-for-users.md](readme-for-users.md), [update-check.md](update-check.md)

## What

The apps use work by others under licences that ask for a credit: the copyright and licence text has to come with the
apps. Make sure every one of them is credited.

- **Lucide** icons, version 1.53.0 (ISC licence), chosen 2026-10-08 as the icon set of both apps for the UI redesign. The
  icon font is in `Shared/AzurLaneModManager.Ui/Resources/Fonts/lucide.ttf`, its whole licence file in
  `Docs/Credits/lucide-LICENSE.txt` (moved there 2026-10-16). Some of its icons (chevron-down, check, x, search, server, download and others) come from the
  **Feather** project, under the MIT licence (Cole Bemis); that part is in the same licence file and needs crediting too.
- **Shizuku**'s API library (`AzurLaneModManager.MobileApp.ShizukuAccess` binds it): MIT licence, which asks for the
  same as Lucide's ISC (the copyright and licence text with every copy). Apps that use Shizuku differ: some thank it in
  their README ("Powered by Shizuku", "thanks to RikkaApps for Shizuku"), some only name and link it where they explain
  the set-up, some do not mention it. Credited all the same (user, 2026-10-16: "lets just credit shizuku as well to be
  safe").
- **The NuGet packages** (MAUI, EF Core, SQLite and the rest): not credited for now (user, 2026-10-16: "dont include
  nuget packages, i have never seen them being credited").

## Done (2026-10-16)

Where the credits show (user, 2026-10-16): a screen of its own in the app, opened from the settings, and a directory of
its own in the repository's `Docs/`.

- **`Docs/Credits/`**: a `README.md` with a row per credited work (name, version, what it is used for, licence) and each
  licence's full text as a file (`lucide-LICENSE.txt`, `shizuku-api-LICENSE.txt`). These files are the only copies.
- **`AzurLaneModManager.Ui`** embeds every `*-LICENSE.txt` of that directory and lists the works in `ThirdPartyCredits`
  (`ThirdPartyCredit`: name, version, what it is used for as `CreditUse`, licence name, website, and the licence's text),
  so both apps can show them.
- **The mobile app:** Settings has a new "About" group with "Credits", which opens `CreditsPage`: a card per work with
  its use and version, "Licence · ISC" or "· MIT" (a tap shows the full text), and "Website" (opens the browser). The
  texts are in `DisplayableText.Credits` (to be reviewed with the others, see [review-all-texts.md](review-all-texts.md)).

Checked on MuMu (Release build): the settings show "About > Credits", the credits page shows both works, a licence opens
and closes, and "Website" opens the browser.

## Done (2026-10-17): the desktop app

The desktop app's settings have the same "About > Credits", with Lucide only (it does not use Shizuku).
`ThirdPartyCredits` holds each work and a list per app (`MobileApp`, `DesktopApp`); each app registers its own list as
`CreditedWorks`. The credits themselves are one shared view (`CreditsView`, with `CreditsViewModel` and `CreditItem`,
moved from the mobile app into `AzurLaneModManager.Ui`); each app's `CreditsPage` places it, the desktop's with a back
arrow and the title as in the mockup. Checked in Windows Sandbox (the page, a licence, back) and on MuMu (unchanged,
both works).

## Open points

- The look of the page: to judge by the user on the phone.
