# The Android app opens itself again after its update

- **Status:** Open, on hold (2026-12-20): some phones already open the app again by themselves, see below
- **Origin:** user, 2026-12-20, at the update from test release 0.1.0 to 0.1.1: the app closed for the install and
  Android showed its home screen
- **Related:** [self-update.md](self-update.md), [getting-started.md](../../Docs/getting-started.md)

## What

Android closes the app to install its update. The user then has to open it again, and it can look like a crash. The
desktop app does open itself again.

The app cannot do this with its own rights: since Android 10, an app in the background may not open its own screen.
Shizuku can: a command it runs (`am start` with the app's main activity) is not held to that.

## Android sometimes does it itself

At the update from test release 0.1.2 to 0.1.3, on a Samsung phone with Android 17, the app opened again by itself, less
than a second after the install. Nothing in the app asked for that. Android's system UI did it, as its log shows:

- At the install, `com.android.wm.shell.packageupdate.PackageUpdateController` noted that the app's task was open
  ("onPackageUpdateRequested for task"), and put its own screen (`PackageUpdateActivity`) in that task while the app
  was stopped.
- When the install was done, it started the app's main activity again in the same task ("launching the base intent and
  removing placeholder").

The app's task was open under Google Play Protect's dialog at that moment. At the update from 0.1.1 to 0.1.2, on the
same phone, the app did not open again; that log is gone, so why is not known. It may depend on which task Android
watched at the moment of the install, or on the phone's system version. Android's documentation does not describe it.
Other devices may never do it, and MuMu (Android 12) did not.

So the guide's line that the app has to be opened again stays. Before building this item: check on newer phones how
often Android already does it (`logcat` with the tag `ShellPackageUpdate` shows it), and keep Shizuku from opening the
app a second time when Android already did.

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

- None for now: the Updates row does not say that the app closes for the install (user, 2026-12-20); the guide says it.
