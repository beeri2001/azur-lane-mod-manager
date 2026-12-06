# [Android] Finding mods already in Azur Lane

Main page > **Mods found in Azur Lane**

> **Important:** You need [Shizuku](setting-up-shizuku.md) running for the app to look through the game's files.

The Android app finds mods that are already in Azur Lane, also ones put there without the app, such as mods copied by hand.

## Library mods already in the game

Each time **Mod library** opens, the app checks your mods against the game's files.<br>
A mod whose files are all in Azur Lane shows as **Installed**.<br>
If only some of its files are there, it shows **Broken install**.<br>
If none are left, it shows **No longer installed**.<br>
A broken install is checked again each time: when all its files are back, it becomes **Installed**.

## Modded files the library does not know

At its first start, the app scans the game's files and compares them with Azur Lane's own file lists.<br>
When it finds modded files that no mod in the library knows, the main page shows **Mods found in Azur Lane**, with how many files it found and their size.

*Mods found in Azur Lane on the main page:*<br>
<img src="../../Resources/Images/android-mods-found.png" alt="Main page with the Mods found in Azur Lane card" width="640">

Tap **Send to mod server** to send the files.<br>
Sending needs the mod server to be reachable and to have room on its disk.<br>
Files that could not be sent are offered again at the next scan.

Then [import them with the desktop app](../Desktop/importing-mods.md#files-from-the-android-app).<br>
After the import and the next [library sync](syncing-the-mod-library.md), the app finds the new mods in the game and shows them as **Installed**.

## Scanning again

**Settings** > **Game files** > **Scan for unknown mods** scans the game's files again and shows the last result.

Files you already sent are not offered again.<br>
**Offer sent files again** makes the card offer them again.<br>
Tapping it does not send or delete anything.

## Installing over unknown modded files

If installing a mod would replace modded game files that the library does not know, the app asks first, in the mod's details.<br>
Tap **Install anyway** to install the mod over the files unknown by the library.<br>
Uninstalling that mod later does not bring those modded files back.
