# Mods with a broken install cannot be uninstalled directly

- **Status:** Open
- **Origin:** found 2026-12-03, while writing the feature pages
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md),
  [deleted-mod-stays-installed.md](deleted-mod-stays-installed.md)

## What

In the Android app, a mod that is a "Broken install" or "No longer installed" only offers Install, on its card and on
its details page. Its remaining files in the game can only be removed by installing it first and uninstalling it then.
If the install cannot work, they cannot be removed. Read in the code.

## Cause

- `ModInstallActions.ToggleAsync` uninstalls only installed mods and mods deleted on the mod server, and installs every
  other one.
- `ModDetailsViewModel.IsUninstallButtonVisible` is only true for a mod that changed since it was installed.

`ModInstaller` itself can uninstall a mod in any of these states, since
[deleted-mod-stays-installed.md](deleted-mod-stays-installed.md).

## Open points

- A second button on the details page, Uninstall next to Install, as a mod that changed since it was installed has.
- Decide whether "No longer installed" needs it too: the game replaced at least one of its files, but the others may
  still be there.
