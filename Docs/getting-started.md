# Getting started

> **Important:** the Azur Lane Mod Manager Android app needs [Shizuku](https://github.com/RikkaApps/Shizuku/releases), a separate free app, to install mods into Azur Lane.<br>
> The Android app tells you when Shizuku is missing or not running, and walks you through installing and setting it up: see [Set up the phone or emulator](#set-up-the-phone-or-emulator).

You need a Windows PC with internet access, for the ship and skin list the mod server downloads.<br>
You also need a phone or Android emulator with Android 12L (API 32) or newer, on the same local network as the PC.<br>
On Android 12 (API 31)? [Open an issue](https://github.com/beeri2001/azur-lane-mod-manager/issues) so I can look into supporting it.<br>
Only Azur Lane's English (Yostar EN) client is supported.<br>
JP, CN and other clients are not supported yet.

There are three programs:<br>
The desktop app on your PC is where you import and edit mods.<br>
The mod server comes with the desktop app, runs next to it in the Windows tray and holds your mod library.<br>
The Android app on your phone or emulator syncs the library and installs mods into Azur Lane.

## Download the latest release

Download the latest release from the [releases page](https://github.com/beeri2001/azur-lane-mod-manager/releases):

- `AzurLaneModManager-desktop-and-api-win-x64.zip` is the desktop app, with the mod server, for the PC.
- `AzurLaneModManager.apk` is the Android app, for the phone or emulator.
- `AzurLaneModManager-api-linux-arm64.tar.gz` and `AzurLaneModManager-api-linux-x64.tar.gz` are the mod server alone, for Linux.<br>
  You only need one if you want to [run the mod server on Linux](#run-the-mod-server-on-linux).

The Android app is not in an app store: you install the APK yourself.<br>
Copy it to your phone or emulator and open it there.<br>
Android asks you to allow installing apps from that source the first time.<br>
If **App scan recommended** appears, tap **Scan app**, or tap **More details** and then **Install without scanning**.<br>
Google Play Protect shows this for app versions it has not seen before, so it can appear again when you update.

## Set up the PC

1. Extract the zip file.<br>
   The mod library is kept in its `ApiData` directory, so do not delete that.
2. Start `AzurLaneModManager - Desktop`.<br>
   If **Windows protected your PC** appears, click **More info** and then **Run anyway**.<br>
   Windows shows this for apps from publishers it does not know.
3. If Windows Firewall asks, allow access on both private and public networks, because Windows may label your home network as either.<br>
   It can ask more than once: for the mod server (`AzurLaneModManager.Api.Tray`) and for the desktop app (`AzurLaneModManager.DesktopApp`).<br>
   On Windows 11, click **Allow** each time.<br>
   On Windows 10, tick both **Private networks** and **Public networks** each time, then click **Allow access**.<br>
   The Android app can only reach the mod server if you allow the mod server.<br>
   The desktop app only needs access to find a mod server on another device.<br>
   Only devices on the same network can reach the mod server, not anyone on the internet.<br>
   On public Wi-Fi, such as in a café, other people on that network can reach it too while it runs.

The desktop app looks for its mod server and, if none is running, starts the one shipped with it.<br>
The **Mod server** card on **Home** should say **Connected**.

The mod server now has a tray icon.<br>
Its tooltip shows the mod server's state and port (36363 by default).<br>
Its menu has **Open desktop app**, **Start with Windows**, **Open settings file**, **Update**, **Restart** and **Stop**.<br>
After changing a setting, such as the port, click **Restart** so the mod server uses it.<br>
To start the mod server each time you sign in to Windows, turn on **Start with Windows**, in that menu or in the desktop app's **Settings**.

## Set up the phone or emulator

The Azur Lane Mod Manager Android app reads and changes game files through Shizuku, a separate free app.<br>
You do not need to set up Shizuku first: the app guides you through it.

Install the Azur Lane Mod Manager APK on your phone or Android emulator (see [Download the latest release](#download-the-latest-release)) and open it.

On Android 17 (API 37) or newer, Android first asks whether the app may find, connect to and determine the relative position of nearby devices.<br>
Allow this, so the app can reach the mod server.<br>
The wording is Android's own.<br>
Azur Lane Mod Manager only uses this to reach your local network, not for Bluetooth or your location.

The app's Shizuku setup shows where Shizuku stands and what to do next, one step at a time:

1. **Shizuku not installed**: needed to read and change game files.<br>
   Tap **Get Shizuku**: it opens Shizuku's page in the app store, or its [GitHub releases](https://github.com/RikkaApps/Shizuku/releases) when there is no app store.<br>
   Install it from there.
2. **Shizuku not running**: open Shizuku, tap **Start**, then come back.<br>
   **Open Shizuku** takes you there.<br>
   Without root, Shizuku first walks you through wireless debugging.<br>
   On a rooted phone or emulator, Shizuku can start with root.
3. **Permission needed**: Azur Lane Mod Manager needs Shizuku's permission to read and change Azur Lane's files, and to check whether Azur Lane is running.<br>
   Tap **Allow** and allow it.<br>
   If you denied it before, the app shows **Permission denied**: allow it in Shizuku's list of authorised apps, then come back.
4. **Shizuku ready**: Shizuku is running, and Azur Lane Mod Manager can use it.

> **About Shizuku's access:** Shizuku gives the apps you allow in it the same rights as a computer connected over adb, or root on a rooted phone or emulator.<br>
> Those rights reach far beyond Azur Lane: the files of other apps and much of the system.<br>
> Azur Lane Mod Manager only uses them for Azur Lane:
>
> - Reading, writing and deleting files inside Azur Lane's own files directory (`Android/data/com.YoStarEN.AzurLane/files`).<br>
>   Every path is checked before a command runs, and a path outside that directory is refused.
> - Checking whether Azur Lane is running.
>
> The app is open source, so this can be verified by anyone: all usage of Shizuku is in [MobileApp.ShizukuAccess](../AzurLaneModManager/MobileApp/AzurLaneModManager.MobileApp.ShizukuAccess/), and the path check is [AzurLaneFilePathGuard](../AzurLaneModManager/Shared/AzurLaneModManager.AzurLaneFiles/Files/AzurLaneFilePathGuard.cs).

## Connect the apps

The Android app finds the mod server on your local network by itself.<br>
Once it has, the **Mod server** card on its main page says **Connected**.<br>
An emulator on the same PC usually finds it straight away.<br>
If not, see [If the Android app cannot find the mod server](#if-the-android-app-cannot-find-the-mod-server).

## Import mods already in Azur Lane

Mods already in Azur Lane on your phone or emulator can be imported into Azur Lane Mod Manager by sending them from the phone or emulator to the mod server, and importing them in the desktop app.<br>
See [Finding mods already in Azur Lane](Features/Android/finding-mods-already-in-azur-lane.md).

## Import mods

1. In the desktop app, open **Import**.
2. Drop your mods on the page, or choose them.<br>
   You can drop one mod's directory, a directory with several mods in it, or single bundle files.
3. The app reads them and proposes the mods it finds.<br>
   It works out which files form one skin and which ship each mod is for, using a ship and skin list the mod server downloads.
4. Each proposed mod is marked **Ready**, **To approve** or **To fix**.<br>
   Fix names and ships where needed, and leave out mods you do not want.
5. Click **Import [amount] mods** to import them.

## Install mods

The Android app downloads the mod library as soon as it connects to the mod server.<br>
To sync again later, tap the **Library sync** card on the app's main page.

1. Close Azur Lane.
2. Open **Mod library** and tap a mod card to install it.<br>
   Tap it again to uninstall.
3. Open Azur Lane again.<br>
   The app's main page has an **Open Azur Lane** button to quickly do this.

Always close Azur Lane before installing or uninstalling mods.<br>
Mods install from the copy on your phone or emulator, so the mod server does not need to be running.

When two mods replace the same game files, installing the second opens its details, where you can replace the installed one.<br>
Uninstalling deletes the mod's files, and Azur Lane downloads its own files again.<br>
The "i" button on a mod card opens its details.

## Edit and export mods

Open any mod in **Mod library** to change its details, game files and preview, or to keep additional files with it.<br>
Those files stay with the mod but are not installed into Azur Lane.

In **Mod library** you can select mods: Ctrl+click a card, Shift+click to select a range, or hold a card down.<br>
With one or more mods selected, you can export them or delete them.<br>
Export saves one mod, or several as a mod pack, to a directory you can import from again.

## Run the mod server on Linux

You can skip this section if you use the mod server that comes with the desktop app.

The mod server can also run on a Raspberry Pi, a home server or another Linux computer.

The Linux computer needs a 64-bit system, internet access and the same local network as your other devices.<br>
Alpine Linux is not supported.<br>
The mod server uses the ICU and OpenSSL libraries, which most Linux systems already have.

### Start it

1. Check that the system is 64-bit, also on a Raspberry Pi, and whether it is ARM64 or x64.
2. Download and unpack the mod server in the directory where it should stay, such as your home directory.

   ARM64:

   ```
   wget https://github.com/beeri2001/azur-lane-mod-manager/releases/latest/download/AzurLaneModManager-api-linux-arm64.tar.gz
   tar -xzf AzurLaneModManager-api-linux-arm64.tar.gz
   ```

   x64:

   ```
   wget https://github.com/beeri2001/azur-lane-mod-manager/releases/latest/download/AzurLaneModManager-api-linux-x64.tar.gz
   tar -xzf AzurLaneModManager-api-linux-x64.tar.gz
   ```

3. Start the mod server:

   ```
   ./AzurLaneModManager/azurlanemodmanager-api.sh
   ```

   Or start it detached, so it keeps running after you close the terminal:

   ```
   nohup ./AzurLaneModManager/azurlanemodmanager-api.sh > azurlanemodmanager.log 2>&1 &
   ```

   To stop a detached mod server, run `pkill -f azurlanemodmanager-api.sh`.<br>
   The mod server can also [start with the computer](#start-it-with-the-computer).

The mod library is kept in `AzurLaneModManager/ApiData`, so do not delete that.<br>
The settings are in `AzurLaneModManager/Api/appsettings.json`.<br>
After changing the settings, restart the mod server.

If the Linux computer has a firewall, allow the mod server's port (36363 by default) and mDNS (port 5353), which the apps use to find the mod server.<br>
With `ufw`:

```
sudo ufw allow 36363/tcp
sudo ufw allow 5353/udp
```

With `firewalld`:

```
sudo firewall-cmd --permanent --add-port=36363/tcp --add-service=mdns
sudo firewall-cmd --reload
```

### Connect the apps to it

The mod server on Linux starts with an empty library.<br>
To move your mods to it, [export them](#edit-and-export-mods) before you start with these steps.

1. In the desktop app, open **Settings**, enter the Linux computer's address in **Mod server address**, for example `192.168.1.20`, and click **Connect**.
2. Right-click the tray icon of the mod server on your PC and turn off **Start with Windows**.<br>
   Then click **Stop** in the same menu, so the Android app does not connect to that one.
3. Import the mods you exported.

The Android app on a phone finds the mod server on Linux by itself.<br>
On an emulator, enter the same address in the Android app, in **Settings > Mod server address**, and tap **Connect**.

The desktop app remembers the address.<br>
When it cannot reach any mod server, it starts the one on your PC again.

### Start it with the computer

On a Linux system with `systemd`, a service starts the mod server together with the computer, and again if it crashes.

1. Create `/etc/systemd/system/azurlanemodmanager.service` with this text.<br>
   Replace `pi` with your user name, and the path with the place where you unpacked the mod server:

   ```
   [Unit]
   Description=Azur Lane Mod Manager mod server
   Wants=network-online.target
   After=network-online.target

   [Service]
   User=pi
   ExecStart=/bin/sh /home/pi/AzurLaneModManager/azurlanemodmanager-api.sh
   Restart=on-failure

   [Install]
   WantedBy=multi-user.target
   ```

2. Stop the mod server if it is still running, then start the service:

   ```
   sudo systemctl enable --now azurlanemodmanager
   ```

`sudo systemctl restart azurlanemodmanager` restarts the mod server, and `journalctl -u azurlanemodmanager` shows its messages.

### Update it

The mod server on Linux updates from the desktop app, like the one on Windows: see [Update the apps and mod server](#update-the-apps-and-mod-server).

## Resources the mod server downloads

The mod server downloads additional resources from this project's GitHub repository, so they stay current without a new release.<br>
That is the ship and skin list, which the desktop app uses to work out which ship and skin each mod is for.<br>
The mod server downloads them when it starts and every six hours after, so it needs internet access.<br>
It also checks for newer ones when you start an import, so newly added skins are recognised.<br>
When a download fails, it keeps the copy it has.

Until it has a first copy of the ship and skin list, the desktop app cannot import mods: the import page says the ship and skin lists are not there yet.

The mod server also downloads new releases from GitHub, because the apps get their updates from it.<br>
When an app connects, the mod server asks GitHub for the latest release and keeps the answer for six hours.<br>
It downloads a newer release's files as soon as it finds that release.<br>
While GitHub cannot be reached, it keeps offering the last release it found.<br>
Without those files, the apps cannot update.

To download the files only when an app first asks for them, click **Open settings file** in the tray menu and set `DownloadReleaseFiles` under `Updates` to `false`.<br>
Then click **Restart**.

## Update the apps and mod server

Nothing updates by itself: every update starts with your click or tap.<br>
The apps download their updates from the mod server, so they must be connected to it.<br>
Only a released desktop app can update itself: one built from source has no **Update** button.

To update the desktop app and the mod server:

1. In the desktop app, open **Settings** and go to the **Updates** row.<br>
   The update card on **Home** also opens that row.
2. Click **Update**.<br>
   The row shows the download's progress, and **Cancel** stops it.
3. Click **Restart and update**.<br>
   The desktop app and the mod server restart, and your mod library and settings stay as they are.

The desktop app does not update while an import, edit or export is running.<br>
An import you are still reviewing is lost when the app restarts.<br>
Finish it first.<br>
If the mod server cannot update along with it, the row warns that the two may no longer match.<br>
Click **Update app** to go on, or **Cancel** to stop.<br>
When only the mod server is outdated, the row offers **Update mod server**.<br>
A mod server that cannot update itself has to be updated by hand, from the [latest release](#download-the-latest-release).

To update the Android app:

1. In the Android app, open **Settings** and tap **Update** on the **Updates** row.<br>
   The row shows the download's progress, and **Cancel** stops it.
2. Confirm the install in Android's installer.<br>
   The first time, Android asks you to allow Azur Lane Mod Manager to install apps.<br>
   If **App scan recommended** appears, see [Download the latest release](#download-the-latest-release).
3. Open the app again: it closes while Android installs the update.

The update always goes through Android's installer, never through Shizuku.<br>
The Android app does not update while mods are being synced or installed.<br>
If you decline the install, the row says **Update was not installed**, and you can tap **Update** again without downloading it again.<br>
An update signed with another key cannot install over the app, and the row says so.<br>
The Android app only updates itself: update the mod server from the desktop app or the tray menu.

**Update** in the tray menu updates only the mod server, once the new release's files are ready on it.<br>
A desktop app running next to it then shows **Version mismatch** and offers its own update.

## If the Android app cannot find the mod server

Try these in order:

1. If the **Mod server** card says **Permission needed**, tap it and allow the app to connect to nearby devices.<br>
   If Android's settings open instead, allow **Nearby devices** in the app's permissions there, then come back.
2. Connect the phone or emulator and the PC to the same local network.
3. In the PC's firewall, allow the mod server (`AzurLaneModManager.Api.Tray`, port 36363 by default) on both private and public networks.<br>
   Windows may label your home network as either kind.<br>
   Windows Firewall lets the mod server through only on the kinds that are ticked.<br>
   For a mod server on Linux, see [Run the mod server on Linux](#run-the-mod-server-on-linux).
4. Still no connection? Type the address yourself.<br>
   In the Android app, go to **Settings > Mod server address** and enter the address of the computer the mod server runs on, for example `192.168.1.20`.<br>
   If the mod server uses another port, add it: `192.168.1.20:6000`.

If the apps say **Version mismatch**, the mod server and one of the apps are different versions.<br>
The desktop app and the Android app only work with a mod server of exactly their own version: each checks the mod server's version when it connects.<br>
Click or tap the **Mod server** card to open **Settings** at the **Updates** row, and [update](#update-the-apps-and-mod-server) from there.<br>
An app can update from a mod server of another version, so no part has to be updated first.

---

Uses Lucide icons and the Shizuku API.<br>
See [credits and licences](Credits/).
