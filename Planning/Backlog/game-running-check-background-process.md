# "Azur Lane is running" while only a background process of it exists

- **Status:** Done (2026-11-07): a game process without activities no longer counts as running; checked on MuMu and on
  a Samsung phone (Android 16), where the dump needed a fix: see "The phone"
- **Origin:** user, 2026-10-15, on MuMu ("When I tap hipper's card, the app tells me azur lane is running, I am pretty
  sure it's not")
- **Related:** [dont-write-while-game-running.md](dont-write-while-game-running.md), [install-mods-on-the-phone.md](install-mods-on-the-phone.md), [central-shizuku-unavailable-handling.md](central-shizuku-unavailable-handling.md)

## What

Installing and uninstalling refuse while Azur Lane runs (`RequiresAzurLaneClosedException`): the game may have a bundle
open, and replacing it underneath is not worth the risk. `ShizukuAzurLaneGameProcessChecker` decided that with
`pidof com.YoStarEN.AzurLane`, run through Shizuku, so any process of the game counted.

On MuMu (2026-10-15) the game had a process without ever being opened: started at 23:32:15, 0 seconds of CPU time in
13 minutes, no window and not in the recent apps. Android starts an app's process in the background for a broadcast or
a scheduled job of its own, and keeps it parked afterwards. The app said "Azur Lane is running" and refused the
install, while there was nothing the user could close: the game only stops from Android's settings (force stop).
The same can happen on a phone.

## Ways

1. **Leave it.** The user has to force-stop the game in Android's settings, which the message does not say.
2. **Count only a game that really runs** (recommended, built): one whose process has activities.
3. **Name it in the message:** "Azur Lane is running in the background", with how to stop it.

The app itself never stops the game (see [dont-write-while-game-running.md](dont-write-while-game-running.md)); only the
user does.

## What Android shows (MuMu, Android 12, 2026-10-16)

`dumpsys activity processes com.YoStarEN.AzurLane`, per state of the game:

| Game | Process | The process's entry | Task |
|---|---|---|---|
| Open | yes | `cached=false empty=false`, `hasShownUi=true`, an "Activities:" list with its `ActivityRecord`s | yes |
| Minimised (the launcher in front) | yes | the same | yes |
| Parked | yes | `cached=true empty=true`, process state 19 (cached, empty), no "Activities:"; only the services and providers every start of the game sets up (Firebase, Play Games, its downloader) | no |
| Stopped | no | no entry | no |

- **How a parked process comes about:** the game listens for `TIME_SET` and `TIMEZONE_CHANGED` (WorkManager), which
  Android still delivers to apps in the background, and it schedules Google data-transport jobs. Changing MuMu's time
  zone (`cmd alarm set-timezone`) started one, after the game had been opened once and its task removed.
- **Not:** reinstalling this app does not start the game. A force-stopped game is in Android's "stopped" state and gets
  no broadcasts until it is opened again. Removing the game's task (as swiping it away in the recent apps does) ends its
  process too.

## Built (2026-10-16)

- `AndroidProcessDumpReader.ReadActivities` (`AzurLaneFiles`) reads that dump: it finds the entry of the game's main process
  (the line `*APP* ... ProcessRecord{...:com.YoStarEN.AzurLane/...}` and the lines indented under it) and says whether
  it lists an activity of the game (`AppProcessActivities`: `HasActivities`, `NoActivities`, `NotRecognised`).
  "Activities:" also appears further down the dump, in the LRU list, so only the process's own entry counts.
- `ShizukuAzurLaneGameProcessChecker` still runs `pidof` first: no process, not running. With a process it runs the
  `dumpsys` through Shizuku, and the game counts as running unless the dump clearly shows its process without
  activities. A dump it cannot read counts as running, as the process alone did before: the safe side.
- Tests (`AndroidProcessDumpReaderTests`) read the four real dumps from MuMu (`ProcessDumps/*.txt` in the test project), plus
  activities outside the process's entry, another app's process and activities, and a dump without an entry.

**Checked on MuMu** (Release build): with the game parked, a tap on a card installed the mod; with the game open and
then minimised, the uninstall was refused with "Close Azur Lane before installing or uninstalling mods."

## The phone (Samsung, Android 16, 2026-11-07)

- **The four states look as on MuMu**, with one difference: removing the game's task ended its process, and Android
  started a parked one again within seconds, without a time zone change.
- **The dump writes one detail's value on a line of its own**, without indent ("isMLException=", then "false"), in the
  middle of the game's entry. The reader took that line as the end of the entry, so it never reached "Activities:" and
  read an open game as parked: installs would have gone ahead while the game ran. Not an unknown form, so the "not
  recognised" safe side did not catch it. Whether the line comes from Samsung or from Android 16 is not known; MuMu's
  Android 12 does not write it.
- **Fixed:** a line without indent continues the line before it; the entry ends at the next indented line that is not
  indented further.
- **Tests:** the four phone dumps (`ProcessDumps/phone-*.txt`), cut after the "OOM levels" section so they name no other
  apps of the phone.
- **Checked on the phone** (Release build): with the game open, an install was refused; with the game parked (its task
  removed, its process back without activities), installing and uninstalling went ahead.
