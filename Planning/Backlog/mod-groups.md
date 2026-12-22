# Mod groups and group installing

- **Status:** In progress: needed before the first release (2026-12-09); the Api's groups (2026-12-18) and the favourites in both apps (2026-12-19) are built; creating other groups comes later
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
- **Installing the favourites skips one whose game file is a modded file that is not from the library**, and names it
  afterwards (2026-12-19, user).
- **The screens** (2026-12-19, user): a heart in the top left of a favourite's card and a "Favourites" filter in both
  libraries; "Install" and "Uninstall" for all favourites only on the Android app's home screen, without a screen to check first.
  A mod's details page has the heart too: in the desktop app to the right of its name, whose field gets shorter for it, and in
  the Android app to the right of the install button (2026-12-20, user).

## Built (2026-12-18 and 2026-12-19): the Api

- `GET /mod-groups` lists the groups with their members; `POST /mod-groups/{groupId}/mods` adds one or more mods, all or
  none; `DELETE /mod-groups/{groupId}/mods/{modId}` takes one out. Adding answers 409 with the mods in the way when mods
  overlap that may not, and takes out only the members the user agreed to. See [../api.md](../api.md)'s "Mod groups".
- Committing an edit of a mod checks the same for the files it adds, in every group the mod is in.

## Built (2026-12-19): the apps

- **Both apps** read the groups through `ModGroupService` (the `ModGroups` project). A change goes to the Api first, and the
  app then reads the groups again. The phone keeps a copy in its catalog, renewed with every sync, so the favourites show
  without the mod server; changing them needs it. A favourite whose mod is not on the phone yet shows after the next sync.
  Before each change the app checks that the mod server is still there (2026-12-22, user): a phone gets no answer at all
  from a PC whose mod server stopped, so the change and then reading the groups again each took their whole 30 seconds,
  and a tap on a heart seemed to do nothing. Now the notice comes within the check's three seconds, and at once for the
  next heart.
- **The heart** is on the cards of the favourites and on a mod's details page. In the desktop
  library it also shows on another card while the pointer is over it; in the Android library another card has none, so a
  mod is added on its details page (2026-12-19, user). The favourites filter, a heart with their number, stands before
  the type filter.
- **A change on the other device:** the desktop app reads the groups again each time its window gets the focus
  (`ModGroupRefreshService`), so a heart changed in the Android app shows there at once. The Android app gets the desktop
  app's changes with its next sync (2026-12-19, user).
- **The notice** (`FavouritesNoticeView`), at the bottom of the page, asks before an overlapping favourite is replaced, and
  says why a change did not happen. Adding or removing a favourite shows nothing but the heart (2026-12-19, user).
- **The desktop app** adds or removes several selected mods with one button in the selection bar. An edit that would make two
  favourites overlap is not saved at first: the changes card names the mods that would leave, and "Save" becomes
  "Replace".
- **The Android app's home page** has a card with how many favourites are installed, "Install" and "Uninstall"
  (`ModGroupInstaller`). It installs what is not installed as it is now (also outdated, broken and no longer applied mods),
  and takes out installed mods that are in the way. A button with nothing to do is hidden (2026-12-19, user).

## Answered

- **Group state** is derived from its mods, not stored.
- **Failure halfway:** what was installed stays, the others go on, and the card names the mods that failed or were skipped.
  Only what stops every mod stops the run: the game is running or not installed, or its files cannot be reached.

## Keep in mind for user feedback

- **The Android library shows no empty hearts** (2026-12-19, user): they looked busy on every card, and a phone has no
  pointer to show them under, as the desktop app does. The cost is that adding a favourite takes a trip to the mod's
  details page. If users cannot find how to add one, or find it slow, look at this first: empty hearts on every card
  worked too, and was only dropped for its looks.

## Left for later

- Creating, naming and deleting groups; the favourites group is the only one.
- A mod deleted on the mod server leaves its groups, so "Uninstall" does not take it out of the game when it is still
  installed; its card in the library does.

## Note for the installer

Installing a group is the existing install of one mod, for each mod in turn. The favourites never overlap each other, so no
plan over the whole set is needed; each mod's own plan still finds the overlaps with other installed mods.
