# Mod groups and group installing

- **Status:** In progress: needed before the first release (2026-12-09); the Api's groups are built (2026-12-18), the apps' screens are designed and come next
- **Origin:** user, 2026-09-26 ("feature for when installing individual mods works: group-installing, or groups in general"); 2026-12-09: a quick way to install or uninstall a group of mods, such as favourites, is needed before releasing
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md), [first-release-checklist.md](first-release-checklist.md), [../domain-model.md](../domain-model.md)

## What

A group is a named set of mods, for example "my fleet's skins", that can be installed or uninstalled in one action.
Favourites are the first example: the user marks mods as favourites and installs or uninstalls all of them at once.
"Groups in general" also covers organizing the library with them (browsing and filtering by group).

## Decided (2026-12-18, user)

- **Groups live on the Api** and are shared by the apps. A group is only a list of mods: it says nothing about which are
  installed, which stays the phone's own.
- **The Api has real groups; the apps show one for now: the favourites.** The catalog has a `ModGroup` table (an id, a
  name and a kind; the name is a column, so groups can be added later) and a member table (group, mod, when it was added). The favourites group (`ModGroupKind.Favourites`) comes with
  the catalog, under the same id on the Api and the phone, so it always exists and is never created by an app.
- **A mod can be in several groups**, at most once in each. Deleting a mod takes it out of its groups.
- **Favourites never change the same game file** (2026-12-19, user). When the user adds a mod that shares files with a
  favourite, the app warns that the other mod will leave the favourites, and replaces it only when the user agrees. The
  same goes for an edit that gives a favourite a file of another favourite: the other mod leaves, after a warning. Whether
  a group allows overlapping mods is a column (`AllowsOverlappingMods`), so a later group can differ.
- **"Install all" skips a favourite whose game file is a modded file that is not from the library**, and names it
  afterwards (2026-12-19, user).
- **The screens** (2026-12-19, user): a star in the top left of each card and a "Favourites" filter in both libraries;
  "Install all" and "Uninstall all" only on the Android app's home screen, without a screen to check first.
  A mod's details page has the star too, to the right of its name; the desktop app's name field gets shorter for it.

## Built (2026-12-18 and 2026-12-19): the Api

- `GET /mod-groups` lists the groups with their members; `POST /mod-groups/{groupId}/mods` adds one or more mods, all or
  none; `DELETE /mod-groups/{groupId}/mods/{modId}` takes one out. Adding answers 409 with the mods in the way when mods
  overlap that may not, and takes out only the members the user agreed to. See [../api.md](../api.md)'s "Mod groups".
- Committing an edit of a mod checks the same for the files it adds, in every group the mod is in.
- Not built yet: creating, naming or deleting groups (the favourites group is the only one), the phone's copy of the
  groups, and the apps' screens, with the desktop app's question when the Api refuses an edit for its overlaps.
  Until then the desktop app answers such an edit with its text for a taken name, which is the wrong reason.

## Questions left

- **Group state.** Shown as derived from its mods (all installed, some installed, none), not stored separately.
- **Failure halfway.** Installing a group is a sequence of mod installs; what stays installed when the fourth of six fails.

## Note for the installer

Installing a group is the existing install of one mod, for each mod in turn. The favourites never overlap each other, so no
plan over the whole set is needed; each mod's own plan still finds the overlaps with other installed mods.
