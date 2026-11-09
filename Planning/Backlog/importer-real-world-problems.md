# Problems found importing real downloaded mods

- **Status:** Done (2026-11-09); goal was importing real downloaded mods out of the box, no manual massaging first.
  Points 1 and 2 are decided (2026-10-28); a fresh import through the desktop app (2026-11-07, point 3) found three
  naming changes, all made the same day (a default skin's mod named "<ship> - Default", a mod directory packed with its
  pictures, and the skin's name for mods named after their ship alone); every collection planned as one drop
  (2026-11-09, point 4) found variants with other names, now read as variants. A problem a later import finds is an
  item of its own
- **Origin:** user, 2026-09-27, while testing the install feature with real mods from the PC library
  ("we would like to be able to import these out-of-the-box eventually")
- **Related:** [pc-mod-library-and-api-import.md] (memory), the importer ([../importer.md](../importer.md); the old
  `LoadingBackgroundFilesFormat` and `TypedBundleFoldersFormat` these notes mention were removed on 2026-10-06),
  [install-mods-on-the-phone.md](install-mods-on-the-phone.md)

## 1. (CORRECTED, see below) First guess about the downloaded file's name was wrong

Original note (wrong, kept for the record): a freshly downloaded login-screen file was named `login_260924`, and this was
assumed to be an uploader's own dated filename that needed renaming to the "real" target `login` before importing. That
assumption was wrong and the rename was a mistake — see "What `login_260924` actually is" below. `LoadingBackgroundFilesFormat`
using the file's own name as the target verbatim (`AssetBundles/loadingbg/<file name>`) is correct, and needs no change: the
downloaded file's own name usually already IS the real bundle name.

## What `login_260924` actually is (found 2026-09-27, testing a real install)

`AssetBundles/loadingbg/` on the device holds a whole family of dated login variants: `login` (a fallback/default),
`login_0401`, `login_0813`, `login_0820`, `login_20260401us`, `login_20260813us`, `login_doa`, and a genuine
`login_260924`. The game rotates in a date- or event-specific login screen rather than always showing the same one (the same
kind of randomness the user already knew about for loading screens, just not realised to also apply to login screens). The
downloaded mod's file name, `login_260924`, was the real, intended target bundle all along - renaming it to plain `login`
(what happened in this test) targets the wrong bundle, and installing it changed nothing visible in the game, because the
game was showing `login_260924` (today, 2026-09-27, being in that window), not the generic `login`.

**For later:** nothing to fix in the importer for this - it already uses the file's own name unchanged, which is correct.
The lesson is for using it: don't rename a login/loading background file before importing unless there is a real reason to
believe its name is wrong, and check what the game currently has under `AssetBundles/loadingbg/` before assuming which
bundle is "the" login screen. A dated suffix in the file's name is very likely the real, specific bundle it replaces.

**Decided (user, 2026-09-27): not changing the importer for this now**, except for the manual rename used to test this one
file. Two things to account for later, when import and tracking of loading-backgrounds is revisited:
- **Importing:** a directory of loose loading/login background files can hold several dated/event variants of what is really
  the same slot (`login`, `login_0813`, `login_260924`, ...); right now each becomes its own unrelated mod, with no notion
  that they compete for the same moment in the game's rotation.
- **Tracking:** `ModInstaller`'s "no longer applied" check only compares a mod's own recorded target file against what is on
  disk; it has no idea the game might be showing a *different* bundle from the same rotation right now, so "installed"
  correctly means "our bytes are in that specific file", not "this is what the game is currently displaying". Whether that
  distinction needs to be visible to the user is undecided.

**Decided (user, 2026-10-28):**
- **Variants competing for one slot:** fine as it is; each variant stays a mod of its own.
- **"Installed", not "showing":** the apps only say whether a mod's files are in the game ("installed"), never which of
  several rotating files the game shows right now. Tracking rotating files (loading and login screens) would be a new
  feature of its own, not part of this item.

See also [assetbundles-directory-survey.md](assetbundles-directory-survey.md), which will give a fuller picture of which
other directories behave like `loadingbg` (several files competing for one visible slot).

## 2. `LoadingBackgroundFilesFormat` names a mod after its containing directory

The format names a loose file `"<file name> (<containing directory name>)"`. For the real `Small Files\<date>\` layout this
means every background/login mod imported from one date directory gets the same noisy `(2026-09-27)` suffix, which says
nothing about the mod and is identical across every mod imported from that directory in one go. Confirmed while importing
the renamed `login` file from a scratch directory named `login-src`: the mod became `"login (login-src)"`. Worth reconsidering
the naming rule for this format specifically (maybe just the file name, with the date recorded elsewhere if it matters).

**Decided for the new importer (2026-09-29, [../importer.md](../importer.md), decision 3):** a loose bundle is named after
the file alone; only when two proposals in one import would get the same name (two different `login` files in
`Small Files`) do both get their directory's name added.

## 3. A fresh import through the desktop app (2026-11-07)

A mod pack of about a thousand mods, a few directories of a downloaded collection and a directory of new downloads,
dropped on the import page. The plans matched the earlier run; the review showed what follows.

- **As designed:** a mod directory holding a bundle of another skin (such as a `botelan` among `bote` bundles) is
  invalid (`FilesOfOtherSkin`) until the stray file is removed from the directory.
- **Done (user, 2026-11-07): a mod named for a default skin says so.** A mod named from the ship list (`BundleGrouper`,
  for the mods split from a dump) gets "<ship> - Default" for the ship's default skin, as another skin gets
  "<ship> - <skin>", instead of the ship's name alone. A retrofit keeps its own name, which says "(Retrofit)". An
  image named after the ship alone still goes to that mod (`SplitModImageMatcher` compares names without a trailing
  "Default").
- **Done (user, 2026-11-07): a mod directory with a generic name.** When a mod directory is an inner `mod` (or `Mod`)
  directory, next to only images, the mod was called "mod", and two such mods in one import blocked each other as "name
  used twice". Decided by shape, not by the name: a directory holding one mod directory of one skin and otherwise only
  images, at least one, is the mod (`WrappedModDirectoryRecognizer`), with its name and the largest image of either
  directory as the preview. Directories without bundles next to it, such as extracted sprites, are reported as in a mod
  directory (user).
- **Done (user, 2026-11-07): one name for two different mods in one import.** A mod directory named after its ship alone
  (one directory with the default skin, another with a later skin of the same ship) gave both mods the ship's name. Such
  skins, when their name clashes, now get their skin's name as a dump's skin does (`SkinNameAdder`), and the user
  approves it in the review. A skin in two versions, a Live2D or Spine bundle in a loose game directory and the same
  skin's static painting in a dump, still gives both the same "<ship> - <skin>": the user renames one in the review
  (user: no problem).

## 4. Every collection planned as one drop (2026-11-09)

Every collection of the PC's library, planned as one drop with the current importer and checked as the review checks it,
against all the problems found before: every skin has its ship, story paintings are only the story characters, painting
parts stay with their skin, split mods are named "<ship> - <skin>", linked skins (dual-form, double voice) stay one mod,
and copies, stray files and files that are no bundle are left out or kept as decided.

- **Done (user, 2026-11-09): variants with other names.** A directory holding two mod directories of one skin, named
  `pube` and `v1` (or `For Global` and `For JP`), next to the mod's pictures, gave two mods named after the inner
  directories, without a preview: only names like versions or region codes made variants. The wrapped mod directory
  (point 3) now also holds several mod directories of the same skin, each a variant named "mod (variant)", with the
  outer directory's picture when it has none of its own.
- **Kept (user, 2026-11-09): duplicates in one drop.** Collections that hold the same mods (a collection and a dump of
  all of it next to its own directories) give mods with the same name and identical files, which the user leaves out
  in the review as for any name used twice: the drop does hold them twice.

## Not a problem, but worth noting

`TypedBundleFoldersFormat` imported the one real skin mod directory (`Amagi(CV) - Throne of Fallen Petals Mod [live2d]`)
correctly on the first try, pointed directly at that mod's own directory.
