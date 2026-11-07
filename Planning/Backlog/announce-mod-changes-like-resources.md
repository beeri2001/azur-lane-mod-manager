# Tell the apps about mod changes the way the ship list's are told

- **Status:** Not planned (2026-11-07): the user's decision; the sync button brings the mod server's changes when the
  user wants them
- **Origin:** user, 2026-11-06, while deciding [apps-follow-the-mod-servers-ship-list.md](apps-follow-the-mod-servers-ship-list.md)
- **Related:** [apps-follow-the-mod-servers-ship-list.md](apps-follow-the-mod-servers-ship-list.md), [../api.md](../api.md)

## What

The apps now learn that the mod server holds another ship list through a version check made only when needed
(`FetchableResourceVersionService`, at the moments listed in the related item). Mods that change on the mod server while
an app stays connected (uploaded, edited or deleted by another app) are not told the same way: the phone sees them at
its next sync, the desktop app's library when it reads the mods again.

The idea is to tell mod changes through the same kind of check, so the apps follow them at the same moments. How the mod
server versions its catalog, and which moments fit the mods, is still to be decided.
