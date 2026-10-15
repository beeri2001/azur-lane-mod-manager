# "Azur Lane is running" while only a background process of it exists

- **Status:** To do; way 2 below is recommended, not decided
- **Origin:** user, 2026-10-15, on MuMu ("When I tap hipper's card, the app tells me azur lane is running, I am pretty
  sure it's not")
- **Related:** [dont-write-while-game-running.md](dont-write-while-game-running.md), [install-mods-on-the-phone.md](install-mods-on-the-phone.md), [central-shizuku-unavailable-handling.md](central-shizuku-unavailable-handling.md)

## What

Installing and uninstalling refuse while Azur Lane runs (`RequiresAzurLaneClosedException`): the game may have a bundle
open, and replacing it underneath is not worth the risk. `AzurLaneGameProcessChecker_Shizuku` decides that with
`pidof com.YoStarEN.AzurLane`, run through Shizuku, so any process of the game counts.

On MuMu (2026-10-15) the game had a process without ever being opened: started at 23:32:15, 0 seconds of CPU time in
13 minutes, no window and not in the recent apps. Android starts an app's process in the background for a broadcast or
a scheduled job of its own, and keeps it parked afterwards. The app said "Azur Lane is running" and refused the
install, while there was nothing the user could close: the game only stops from Android's settings (force stop).
The same can happen on a phone.

## Ways

1. **Leave it.** The user has to force-stop the game in Android's settings, which the message does not say.
2. **Count only a game that really runs** (recommended): one with a window, or a process Android has not parked in the
   background. Both can be read through Shizuku (`dumpsys activity` / `dumpsys window`, or the process's importance).
   A parked process without a window has not loaded the game, so it has no bundle open. Needs care to read reliably on
   both MuMu and the phone, and tests with the output of both.
3. **Name it in the message:** "Azur Lane is running in the background", with how to stop it.

The app itself never stops the game (see [dont-write-while-game-running.md](dont-write-while-game-running.md)); only the
user does.

## Open

- What `dumpsys` shows for the game while it is open, minimised and parked, on MuMu and on the phone.
