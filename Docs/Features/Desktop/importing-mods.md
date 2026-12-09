# [Desktop] Importing mods

**Import** > Drop or choose mods

Drop directories or files on **Import**, or choose them there.<br>
Several can be dropped at once.<br>
The import only reads the given files and never edits, moves or deletes them.

*Import page:*<br>
<img src="../../Resources/Images/desktop-import.png" alt="Import page with its drop area" width="640">

When the app receives mods to import, it will open the [review](reviewing-mods-before-import.md) in order for them to be reviewed before importing.

## What can be imported

Directories can hold one mod, many mods, or game files of many mods mixed together.<br>
Single bundles work too.

The app imports skins, character paintings, loading screens, faction loading screens and login screens.<br>
It cannot import other kinds of mods yet.<br>
The app does not read archives, so extract them first.

The preview comes from the mod's images, or from its game files if there are none.<br>
Other files, such as notes, are kept as [additional files](editing-mod-details.md#additional-files).

If something is not imported correctly, feel free to [open an issue](https://github.com/beeri2001/azur-lane-mod-manager/issues).

## Files from the Android app

The Android app can send modded files it [finds in Azur Lane](../Android/finding-mods-already-in-azur-lane.md) to the mod server.<br>
The **Import mods** tile on **Home** then turns green and shows **[amount] files from Android to import**.<br>
On **Import**, a line shows how many files are waiting and their size.

*Import mods on Home, with files from Android waiting:*<br>
<img src="../../Resources/Images/desktop-import-from-android.png" alt="Home with the green Import mods tile and files from Android to import" width="640">

Click its **Import** button to open the files in the [review](reviewing-mods-before-import.md), where they are reviewed like any other import.<br>
After the import, the files are removed from the mod server.<br>
Cancelling the review keeps them waiting.

**Discard** asks first, then deletes the files from the mod server.<br>
The Android app does not offer them again.

## Mods that failed to import

Mods that failed to import are listed on **Import**, under **Not imported**, until they are imported or forgotten.<br>
**Review** opens them in the review, to fix what stopped them and import them again.<br>
**Forget** removes a mod from the list.
