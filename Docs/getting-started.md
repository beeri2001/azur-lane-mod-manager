# Getting started

> **Important:** the Android app needs [Shizuku](https://github.com/RikkaApps/Shizuku/releases), a free Android app, to install mods into the game.<br>
> The Android app tells you when Shizuku is missing or not running, and walks you through installing and setting it up: see [Set up the phone or emulator](#set-up-the-phone-or-emulator).

You need a Windows PC with internet access, for the ship and skin list the mod server downloads.<br>
You also need a phone or Android emulator with Android 12L (API 32) or newer, on the same local network as the PC.<br>
On Android 12 (API 31)? [Open an issue](https://github.com/beeri2001/azur-lane-mod-manager/issues) so I can look into supporting it.<br>
Only Azur Lane's English (Yostar EN) client is supported.<br>
JP, CN and other clients are not supported yet.

There are three programs:<br>
The desktop app on your PC is where you import and edit mods.<br>
The mod server comes with the desktop app, runs next to it in the Windows tray and holds your mod library.<br>
The Android app on your phone or emulator syncs the library and installs mods into the game.

## Download the latest release

Download the latest release from the [releases page](https://github.com/beeri2001/azur-lane-mod-manager/releases):

- The desktop app, with the mod server, for your PC.
- The Android app's APK, for your phone or emulator.

The Android app is not in an app store: you install the APK yourself.<br>
Copy it to your phone or emulator and open it there.<br>
Android asks you to allow installing apps from that source the first time.

## Set up the PC

Start the desktop app.<br>
It looks for its mod server and, if none is running, starts the one shipped with it.<br>
The mod server card on **Home** should say **Connected**.

The mod server now has a tray icon.<br>
Its tooltip shows the mod server's state and port (36363 by default).<br>
Its menu has **Open desktop app**, **Start with Windows** and **Stop**.<br>
To start the mod server each time you sign in to Windows, turn on **Start with Windows**, in that menu or in the desktop app's **Settings**.

## Set up the phone or emulator

The Android app reads and changes game files through Shizuku, a separate free Android app.

1. Install the Android app's APK on your phone or Android emulator (see [Download the latest release](#download-the-latest-release)) and open it.<br>
   Its Shizuku setup walks you through the next steps.
2. Get Shizuku from its [GitHub releases](https://github.com/RikkaApps/Shizuku/releases).
3. Open Shizuku and start it.<br>
   Without root, Shizuku walks you through wireless debugging first.
4. Allow the Android app in Shizuku.

On a rooted phone or emulator, Shizuku can also start with root.

## Connect the apps

The Android app finds the mod server on your local network by itself.<br>
Once it has, the mod server card on its main page says **Connected**.<br>
An emulator on the same PC usually finds it straight away.<br>
If not, see [If the Android app cannot find the mod server](#if-the-android-app-cannot-find-the-mod-server).

## Import mods

1. In the desktop app, open **Import**.
2. Drop your mods on the page, or choose them.<br>
   You can drop one mod's directory, a directory with several mods in it, or single bundle files.<br>
   Downloaded mods can keep their layout.
3. The app reads them and proposes the mods it finds.<br>
   It works out which files form one skin and which ship each mod is for, using a ship and skin list the mod server downloads.
4. Each proposed mod is marked **Ready**, **Needs a look** or **Cannot be uploaded yet**.<br>
   Fix names, ships and previews where needed, and leave out mods you do not want.
5. Click **Import 3 mods** (the button shows the count) to upload them to the mod server.

Later, open any mod in **Mod library** to change its details, game files and preview, or to keep additional files with it.<br>
Those files stay with the mod but are not installed into the game.<br>
To tag, delete or export several mods at once, Ctrl+click or Shift+click to select them.<br>
Export saves one mod, or several as a mod pack, to a directory you can import from again.

## Install mods

The Android app downloads the mod library as soon as it connects to the mod server.<br>
To sync again later, tap the **Library sync** card on the app's main page.

1. Close Azur Lane.
2. Open **Mod library** and tap a mod card to install it.<br>
   Tap it again to uninstall.
3. Open Azur Lane again, for example with **Open Azur Lane** on the app's main page.

Always close Azur Lane before installing or uninstalling mods.<br>
Mods install from the copy on your phone or emulator, so the mod server does not need to be running.

When two mods replace the same game files, installing one tells you to uninstall the other first.<br>
Uninstalling deletes the mod's files, and the game downloads its own files again.<br>
The "i" button on a mod card opens its details.

## If the Android app cannot find the mod server

Check these in order:

1. Your phone or emulator and your PC are on the same local network.
2. Your PC's firewall allows the mod server's port, 36363 by default.
3. Still no connection? Type the address yourself.<br>
   In the Android app, go to **Settings > Mod server address** and enter your PC's address, for example `192.168.1.20`.<br>
   If the mod server uses another port, add it: `192.168.1.20:6000`.

If the apps say **Version mismatch**, the mod server and one of the apps are different versions.<br>
Install the same version of all three.

---

Uses Lucide icons and the Shizuku API.<br>
See [credits and licences](Credits/).
