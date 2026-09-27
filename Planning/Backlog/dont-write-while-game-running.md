# Don't write or delete mod files while Azur Lane is running

- **Status:** Idea, safety concern raised while testing real installs
- **Origin:** user, 2026-09-27 ("if Azur Lane is running, I don't know if it is safe to replace bundles. Maybe we should
  make sure we don't write/delete any files to Azur Lane while Azur Lane is running")
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md), [rule-never-stop-azur-lane-from-the-app.md]
  (memory: the app may open the game, but must never stop/kill it)

## The concern

The game may have a bundle file open (memory-mapped or otherwise) while it runs. Replacing or deleting that file from
underneath a running process could behave unpredictably: at best the game just keeps using its old in-memory copy until
restarted, at worst something worse (a crash, a half-read asset, undefined behaviour depending on how the engine opened the
file). This is unverified either way; only tested so far with the game closed.

## Options for the installer

1. **Refuse to install/uninstall while the game is running**, with a clear message asking the user to close it first. Needs a
   way to check whether the game process is running (Shizuku can likely do this, similar to how the reader/writer already
   reach the game's files).
2. **Detect it but only warn**, letting the user proceed anyway.

Given the app may open the game (`IGameLauncher`) but must never stop it (existing rule), option 1 (refuse and ask the user
to close it themselves) fits best - the app already never kills the game itself.

## Still open

- Confirm whether replacing/deleting a bundle while the game is running is actually a problem in practice (not verified
  either way), and whether the game's own file access pattern (memory-mapped vs. read-once) matters here.
- How to check "is the game running" through Shizuku/adb (a process check, not a file check).
