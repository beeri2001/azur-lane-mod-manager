# Azur Lane Mod Manager

Keep your Azur Lane mods in one library on your PC, shared with the Android app, and install them on your phone or Android emulator.

*Mod library in the desktop app:*<br>
<img src="Docs/Resources/Images/desktop-mod-library.png" alt="Mod library in the desktop app" width="640">

*Mod library in the Android app:*<br>
<img src="Docs/Resources/Images/android-mod-library.png" alt="Mod library in the Android app" width="640">

Import and edit mods in the desktop app on Windows.<br>
The library lives in a small mod server that comes with the desktop app and runs in the tray.<br>
The Android app copies the library over your local network and installs mods into the game through Shizuku, a free app that gives it access to game files.

> **Important:** the Azur Lane Mod Manager Android app needs [Shizuku](https://github.com/RikkaApps/Shizuku/releases), a separate free app, to install mods into the game.<br>
> The Android app tells you when Shizuku is missing or not running, and walks you through installing and setting it up.

Only Azur Lane's English (Yostar EN) client is supported.<br>
JP, CN and other clients are not supported yet.

## Desktop app

- Importing mods / mod directories.
- Recognizing the ship and skin of each mod.
- Reviewing mods before import.
- Searching and filtering the mod library.
- Editing mod details and previews.
- Exporting mods and mod packs.
- Updating the app and the mod server.

*Reviewing mods before import:*<br>
<img src="Docs/Resources/Images/desktop-import-review.png" alt="Reviewing mods before import" width="640">

## Android app

- Syncing the mod library from the mod server.
- Installing and uninstalling mods with one tap.
- Installing without the mod server running.
- Guided Shizuku setup.
- Opening Azur Lane from the app.
- Updating the app from the mod server.

*Main page of the Android app:*<br>
<img src="Docs/Resources/Images/android-home.png" alt="Main page of the Android app" width="640">

## Requirements

Desktop app and mod server:

- Windows PC
- Internet access, for the ship and skin list the mod server downloads

Android app:

- Phone or Android emulator with Android 12L (API 32) or newer.<br>
  On Android 12 (API 31)? [Open an issue](https://github.com/beeri2001/azur-lane-mod-manager/issues) so I can look into supporting it.
- Shizuku
- English (Yostar EN) client of Azur Lane
- Same local network as the mod server

## Download and set up

Releases will be on the [releases page](https://github.com/beeri2001/azur-lane-mod-manager/releases): the desktop app with its mod server, and the Android app as an APK you install yourself.

Start the desktop app on your PC. It starts the mod server for you.<br>
Install the Android app on your phone or emulator and follow its Shizuku setup.<br>
Then import mods on the PC, sync them in the Android app and tap a mod to install it.

[Getting started](Docs/getting-started.md) covers each step, including what to do when the Android app cannot find the mod server.

## Credits

Uses Lucide icons and the Shizuku API.<br>
See [credits and licences](Docs/Credits/).

---

Want to work on the code? Start with [solution layout](AzurLaneModManager/).
