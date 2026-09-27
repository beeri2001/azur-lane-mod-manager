# Mod groups and group installing

- **Status:** Idea; after installing individual mods works
- **Origin:** user, 2026-09-26 ("feature for when installing individual mods works: group-installing, or groups in general")
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md), [../domain-model.md](../domain-model.md)

## What

A group is a named set of mods, for example "my fleet's skins", that can be installed or uninstalled in one action. "Groups in
general" also covers organizing the library with them (browsing and filtering by group). Nothing here is designed yet.

## Questions to settle when it starts

- **Where groups live.** The install state is the phone's own (the Api and desktop app have no say over what is installed),
  but grouping is organization, so it could be catalog data made in the desktop app and synced, or phone-only. A group that is
  only a list of mod ids says nothing about what is installed.
- **Can a mod be in several groups?** Probably yes.
- **Overlap inside a group.** Two mods of one group can target the same game file (two skins for one ship). Installing the
  group has to say which one wins, or refuse, before anything is written.
- **Group state.** Shown as derived from its mods (all installed, some installed, none), not stored separately.
- **Failure halfway.** Installing a group is a sequence of mod installs; what stays installed when the fourth of six fails.

## Note for the installer

The installer plans an install before writing (which installed mods overlap, whether every file is on the phone). Keep that
plan step able to look at a set of mods and not only one, so a group install is that plan over the whole set followed by the
same per-mod install, and not a second code path.
