# The Android app opens itself again after its update

- **Status:** Open (2026-12-20)
- **Origin:** user, 2026-12-20, at the update from test release 0.1.0 to 0.1.1: the app closed for the install and
  Android showed its home screen
- **Related:** [self-update.md](self-update.md), [getting-started.md](../../Docs/getting-started.md)

## What

Android closes the app to install its update. The user then has to open it again, and it can look like a crash. The
desktop app does open itself again.

The app cannot do this with its own rights: since Android 10, an app in the background may not open its own screen.
Shizuku can: a command it runs (`am start` with the app's main activity) is not held to that.

## How

Android starts the new version in the background to report how the install ended (`ApkInstallStatusReceiver`). To check
first: whether Shizuku can be used at that moment, as it has to hand its binder to the new process.

- Open the app only after an update the user started in the app, and only once.
- Do not open it over another app: when the user went on to something else during the install, such as the game, leave
  that in front.
- Without Shizuku (not running, or no permission) nothing happens and nothing fails: the user opens the app by hand.
- The command is fixed and opens only this app. It takes nothing from outside, such as from the mod server.

## Telling the user

Using Shizuku for more than Azur Lane's files is fine, as long as the app is open about it, and it does not touch the
user's privacy or work against them (user, 2026-12-20). So with this change:

- the guide's note about Shizuku's access lists it, as the note now says that the app only uses those rights for Azur
  Lane; it also says that an update never goes through Shizuku, which stays true for the install;
- the app's own text that asks for the permission (`DisplayableText.Shizuku.PermissionRequiredDetail`) names it.

## Open points

- Whether the Updates row also says, before the install, that the app closes and has to be opened again when Shizuku is
  not available.
