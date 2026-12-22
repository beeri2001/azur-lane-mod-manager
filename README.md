# Azur Lane Mod Manager

Keep your Azur Lane mods in one library on your PC, shared with the Android app, and install them on your phone or Android emulator.

*Mod library in the desktop app:*<br>
<img src="Docs/Resources/Images/desktop-mod-library.png" alt="Mod library in the desktop app" width="640">

*Mod library in the Android app:*<br>
<img src="Docs/Resources/Images/android-mod-library.png" alt="Mod library in the Android app" width="640">

Import and edit mods in the desktop app on Windows.<br>
The library lives in a small mod server that comes with the desktop app and runs in the tray.<br>
The Android app copies the library over your local network and installs mods into Azur Lane through Shizuku, a free app that gives it access to game files.

> **Important:** the Azur Lane Mod Manager Android app needs [Shizuku](https://github.com/RikkaApps/Shizuku/releases), a separate free app, to install mods into Azur Lane.<br>
> The Android app tells you when Shizuku is missing or not running, and walks you through installing and setting it up.

Only Azur Lane's English (Yostar EN) client is supported.<br>
JP, CN and other clients are not supported yet.

## Desktop app

- [Importing mods / mod directories](Docs/Features/Desktop/importing-mods.md).
- [Recognising the ship and skin of each mod](Docs/Features/Desktop/recognising-ships-and-skins.md).
- [Reviewing mods before import](Docs/Features/Desktop/reviewing-mods-before-import.md).
- [Searching and filtering the mod library](Docs/Features/Desktop/searching-and-filtering-the-mod-library.md).
- [Marking mods as favourites](Docs/Features/Desktop/marking-mods-as-favourites.md).
- Editing [mod details](Docs/Features/Desktop/editing-mod-details.md) and [previews](Docs/Features/Desktop/editing-mod-previews.md).
- [Exporting mods and mod packs](Docs/Features/Desktop/exporting-mods-and-mod-packs.md).
- [Updating the app and the mod server](Docs/Features/Desktop/updating-the-desktop-app-and-mod-server.md).

*Reviewing mods before import:*<br>
<img src="Docs/Resources/Images/desktop-import-review.png" alt="Reviewing mods before import" width="640">

## Android app

- [Syncing the mod library from the mod server](Docs/Features/Android/syncing-the-mod-library.md).
- [Installing and uninstalling mods with one tap](Docs/Features/Android/installing-and-uninstalling-mods.md).
- [Installing and uninstalling all favourites at once](Docs/Features/Android/installing-and-uninstalling-favourites.md).
- [Finding mods already in Azur Lane](Docs/Features/Android/finding-mods-already-in-azur-lane.md).
- [Installing without the mod server running](Docs/Features/Android/installing-without-the-mod-server.md).
- [Guided Shizuku setup](Docs/Features/Android/setting-up-shizuku.md).
- [Opening Azur Lane from the app](Docs/Features/Android/opening-azur-lane.md).
- [Updating the app from the mod server](Docs/Features/Android/updating-the-android-app.md).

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

Download the latest release:

- [Desktop app and mod server for Windows](https://github.com/beeri2001/azur-lane-mod-manager/releases/latest/download/AzurLaneModManager-desktop-and-api-win-x64.zip) (zip file).
- [Android app](https://github.com/beeri2001/azur-lane-mod-manager/releases/latest/download/AzurLaneModManager.apk) (APK file).

The mod server can also [run on Linux](Docs/getting-started.md#run-the-mod-server-on-linux), such as on a Raspberry Pi or a home server.<br>
You do not need this if you use the mod server on your PC:

- [Mod server for Linux on ARM64](https://github.com/beeri2001/azur-lane-mod-manager/releases/latest/download/AzurLaneModManager-api-linux-arm64.tar.gz) (tar.gz file).
- [Mod server for Linux on x64](https://github.com/beeri2001/azur-lane-mod-manager/releases/latest/download/AzurLaneModManager-api-linux-x64.tar.gz) (tar.gz file).

The Android app is not in an app store: you install the APK yourself.<br>
Older versions and release notes are on the [releases page](https://github.com/beeri2001/azur-lane-mod-manager/releases).

Extract the zip file on your PC and start `AzurLaneModManager - Desktop`.<br>
The desktop app starts the mod server for you.<br>
Install the Android app on your phone or emulator and follow its Shizuku setup.<br>
Then import mods on the PC, sync them in the Android app and tap a mod to install it.<br>
The apps show when an update is available.<br>
Nothing updates until you click or tap to start it.

[Getting started](Docs/getting-started.md) covers each step, including what to do when the Android app cannot find the mod server.

## Credits

Uses Lucide icons and the Shizuku API.<br>
See [credits and licences](Docs/Credits/).

---

Want to work on the code? Start with [solution layout](AzurLaneModManager/).
