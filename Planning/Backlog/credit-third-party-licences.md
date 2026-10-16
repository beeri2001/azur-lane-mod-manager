# Credit the third-party work the apps use

- **Status:** Done for the mobile app (2026-10-16): Lucide and Shizuku on a credits screen opened from the settings, and
  in `Docs/Credits/`; the desktop app shows them once it has a settings screen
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

## Open points

- **The desktop app needs the Lucide credit too** (it uses the same icons): give it a credits screen once it has a
  settings or about screen. The list and the licence texts are already shared (`ThirdPartyCredits` in
  `AzurLaneModManager.Ui`); what is missing is which app uses which work: the desktop app does not use Shizuku, so
  `ThirdPartyCredit` gets the apps that use it, and each app shows only its own.
- The look of the page: to judge by the user on the phone.
