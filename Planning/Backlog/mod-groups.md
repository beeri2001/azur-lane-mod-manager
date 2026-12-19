# Mod groups and group installing

- **Status:** In progress: needed before the first release (2026-12-09); the Api's groups are built (2026-12-18), the apps' screens are being designed
- **Origin:** user, 2026-09-26 ("feature for when installing individual mods works: group-installing, or groups in general"); 2026-12-09: a quick way to install or uninstall a group of mods, such as favourites, is needed before releasing
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md), [first-release-checklist.md](first-release-checklist.md), [../domain-model.md](../domain-model.md)

## What

A group is a named set of mods, for example "my fleet's skins", that can be installed or uninstalled in one action.
Favourites are the first example: the user marks mods as favourites and installs or uninstalls all of them at once.
"Groups in general" also covers organizing the library with them (browsing and filtering by group).
The apps' screens are not designed yet.

## Decided (2026-12-18, user)

- **Groups live on the Api** and are shared by the apps. A group is only a list of mods: it says nothing about which are
  installed, which stays the phone's own.
- **The Api has real groups; the apps show one for now: the favourites.** The catalog has a `ModGroup` table (an id, a
  name and a kind; the name is a column, so groups can be added later) and a member table (group, mod, when it was added). The favourites group (`ModGroupKind.Favourites`) comes with
  the catalog, under the same id on the Api and the phone, so it always exists and is never created by an app.
- **A mod can be in several groups**, at most once in each. Deleting a mod takes it out of its groups.

## Built (2026-12-18): the Api

- `GET /mod-groups` lists the groups with their members; `PUT /mod-groups/{groupId}/mods/{modId}` adds a mod and
  `DELETE` on the same route takes it out. Both answer 204 also when nothing changes, and 404 for a group or mod that
  does not exist (a remove only checks the group). See [../api.md](../api.md)'s "Mod groups".
- Not built yet: creating, naming or deleting groups (the favourites group is the only one), the phone's copy of the
  groups, and the apps' screens.

## Questions left

- **Overlap inside a group.** Two mods of one group can target the same game file (two skins for one ship). Installing the
  group has to say which one wins, or refuse, before anything is written.
- **Group state.** Shown as derived from its mods (all installed, some installed, none), not stored separately.
- **Failure halfway.** Installing a group is a sequence of mod installs; what stays installed when the fourth of six fails.

## Note for the installer

The installer plans an install before writing (which installed mods overlap, whether every file is on the phone). Keep that
plan step able to look at a set of mods and not only one, so a group install is that plan over the whole set followed by the
same per-mod install, and not a second code path.
