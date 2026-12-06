# [Desktop] Exporting mods and mod packs

**Mod library** > Select mods > **Export**

In **Mod library**, select one or more mods:

- Ctrl+click a card to select it.
- Shift+click to select every mod from the last one selected to this one.
- Hold a card down to select it.

Once a mod is selected, a click selects or deselects a mod.

*Selected mods:*<br>
<img src="../../Resources/Images/desktop-mod-selection.png" alt="Mod library with several selected mods" width="640">

Mods can be exported one at a time, or several as a mod pack.<br>
Each mod is exported to a separate sub-directory inside of the target directory.<br>
The mod's information is saved to a file inside of that sub-directory, called `mod-metadata.almm.json`.<br>
Exports never overwrite anything.

*Exporting a mod pack:*<br>
<img src="../../Resources/Images/desktop-export.png" alt="Export of several mods as a mod pack" width="640">

## Importing exported mods

[Import](importing-mods.md) the directory like any other.<br>
Mods come back with their details and preview.<br>
The import looks for the `mod-metadata.almm.json` file inside of the mod's directory, and uses that to import everything about the mod.
