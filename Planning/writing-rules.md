# Writing rules

The rules for every text a user reads: the texts the apps show, and the Markdown files (the READMEs and the docs in `Docs/`).<br>
Set by the user.<br>
Apply them to new texts and to texts that are changed.

## Every text

1. No "the" (nor "a", "this", "its") where the text reads well without it: "Opening the mod library" becomes "Opening mod library", "Its directory holds files of another skin" becomes "Directory holds files of another skin".<br>
   "Its" stays where it says that something belongs to what the same text names: "Mod server cannot open its mod catalogue".
2. Short is good: say what happens, not how ("Syncing mods", not "Syncing to the mod server").
3. "Mod server", never "Api" or "server" alone.
4. "Directory", never "folder" (for now).
5. "Tap" in the Android app, "click" in the desktop app.
6. Sentence case: only the first word and names (Azur Lane, Shizuku) start with a capital.
7. No code names, exception messages or file names the user never sees.
8. No emojis.
9. British spelling, with "-ise": "favourite", "colour", "recognise", "catalogue", "cancelled", "licence", also where another app or a source spells it the American way (Shizuku's "authorized apps").<br>
   Names in code and code samples keep their own spelling (`ModCatalog`).<br>
   "Program" and "dialog" stay: that is how British English writes them for software.

## App texts

Every text the apps show is in `DisplayableText` (`Shared/AzurLaneModManager.DisplayedTexts`).

1. "Device" for the device the app runs on, in both apps ("Could not save on this device").
2. A label (a title, state, hint, button, chip or list line) has no full stop.<br>
   Prose (a dialog's message, the explanation under a setting) ends every sentence with one, also when it is one sentence.
3. A state that is still going on ends in "…" ("Syncing…").
4. " · " joins the parts of a line, the same everywhere: a state and what to do about it ("Sync failed · tap to retry"), a mod's files, a warning.
5. Counts use singular and plural ("1 mod", "2 mods").
6. A failure says what to do next when the user can do something ("· update the app").<br>
   Otherwise it says only what failed.
7. A button is a verb, one or two words where possible ("Save", "Open Azur Lane").<br>
   The names of the commands are written the same way, so a failure reads "Open mod library failed".
8. The user imports mods: "import", never "upload", wherever the user acts.<br>
   "Upload" is only for unfinished uploads, which really are uploads to the mod server that stopped.
9. "Game files" for a mod's game files in general ("4 game files"), "bundle" for one actual file ("Not a Unity bundle").
10. App texts do not speak to the user: no "you" ("Starts the mod server at Windows sign-in"); an instruction is a plain imperative ("Rename it if needed").<br>
    The user reviews proposed mods, never "checks" them.
11. These rules from "Markdown files" apply to app texts too: separate statements are separate sentences (Wording 2), plain words (Wording 3), the names of the apps (Wording 5), no needless qualifiers (Wording 10), UI names exactly as the app shows them (Wording 8), and every claim matches the code (Content 1).
12. A value typed in that is not valid gets a warning saying what to enter, as a plain imperative: "Enter a whole number", not "Not a whole number of GB · enter 5, for example".

## Markdown files

### Wording

1. "Phone or Android emulator" (later in the same text "phone or emulator"), never only "phone": many players use an emulator.
2. Separate statements are separate sentences, each starting on a new line, not one long sentence joined with commas and semicolons.<br>
   A line that the next one follows directly ends with `<br>`: GitHub shows a plain line break in a file as a space.<br>
   A blank line starts a new paragraph.
3. Write as a person would: plain prose, "you", active voice.<br>
   No stock headings ("How it works"), no bold label at the start of every bullet, no repeated sentence openings.
4. Feature lists are short bullets, one feature each, ending with a full stop ("Importing mods / mod directories."), not a description of every option.
5. The apps are "the desktop app" and "the Android app", never "the mobile app": the Android app also runs on an emulator.<br>
   Next to another app (Shizuku), name it "the Azur Lane Mod Manager Android app" or "Azur Lane Mod Manager", and call the other one "a separate app", so "the Android app" never reads as either.
6. The apps are only released on GitHub (perhaps also through winget for the desktop app).<br>
   The Android app is an APK the user installs by hand.<br>
   Never mention the Play Store: a store is "the app store", never "your app store".
7. No general disclaimer, and no licence of the project's own (yet).<br>
   A note on what the app does with powerful access (Shizuku) is not a disclaimer: see "Content".<br>
   Third-party licences are linked through the credits' directory, `Docs/Credits/`.
8. UI names are bold and written exactly as the app shows them, pages too (**Home**, **Settings**, **Mod library**).
9. The author is "I", never "we": the project has one developer.
10. No needless qualifiers such as "for now" or "for example" when the text is not an example.<br>
    A button that does a step quickly is named as such ("The app's main page has an **Open Azur Lane** button to quickly do this."), not as an example.
11. A text that changes with a count uses a placeholder in square brackets (**Import [amount] mods**), not an example number.
12. Requirements are exact: a version is named with its API level ("Android 12L (API 32) or newer").<br>
    For a version that is close but not supported, point to the GitHub issues ("On Android 12 (API 31)? Open an issue so I can look into supporting it.").

### Content

1. Every claim matches the code: check the behaviour, the texts and the order of steps in the code before writing them, and say who does what exactly (the apps check the mod server's version, not the other way round).
2. Every line must be clear to a user; a line that even its author cannot explain is removed, not reworded.
3. Where the app guides the user through something (Shizuku), say so, and mirror the app's own steps with its own texts and buttons, instead of telling the user to do it by hand first.
4. Each section is about its own subject: editing and exporting mods is not explained under importing them.<br>
   Within a section, a blank line separates parts on different subjects (editing, then selecting and exporting).
5. Explain how something is done before what it allows: how to select mods first, then what can be done with the selected mods.
6. The guide starts where the user starts: downloading the latest release, then setting up the PC and the phone or emulator.
7. When the app needs powerful access (Shizuku's adb or root rights), a note says what that access could reach, what the app actually uses it for (verified in the code), and where in the code that can be checked.<br>
   It speaks about the app, not to the reader: "the app is open source, so this can be verified by anyone", not "you can check this yourself".
8. Something the app needs from the network, such as the resources the mod server downloads, gets its own short section: what it is, when it is downloaded, and what does not work without it.
9. A feature page (`Docs/Features/`) gives an overview of its feature: what it does and what the user must know.<br>
   Not every UI element, state or message is explained.<br>
   Say what the feature is good for, simply: exceptions that do not matter to the user are left out.
10. A feature page is in its app's directory (`Docs/Features/Desktop/` or `Docs/Features/Android/`), its title starts with [Desktop] or [Android], and the path to its feature is right under the title: "**Mod library** > Click a mod card > **Edit preview**".

### Notices

- Something the user must have or do, or a main feature does not work (Shizuku to install mods), is a quote starting with `> **Important:**` near the top of the page.<br>
  Not GitHub's `> [!IMPORTANT]` alert: other previews, such as VS Code's, show it as plain text.

### Links

- A link to a README points at the directory that holds it (`AzurLaneModManager/`, not `AzurLaneModManager/README.md`).<br>
  GitHub shows a directory's README on the directory's page.

### Images

- An image has a short caption in italics, ending with a colon, right above it.<br>
  The caption ends with `<br>`, and the image follows on the next line, without a blank line between them.
- The image is an `<img>` tag with an `alt` text and `width="640"`, so it shows smaller than the file.<br>
  The file keeps its full size.

  ```
  *Mod library in the desktop app:*<br>
  <img src="Docs/Resources/Images/desktop-mod-library.png" alt="Mod library in the desktop app" width="640">
  ```

- Images are in `Docs/Resources/Images/`.

### Screenshots

- Mods in a screenshot show only the game's own files and art, never a mod's.<br>
  Check each file against the game's `hashes.csv` (see [game-hash-manifest-files.md](Backlog/game-hash-manifest-files.md)).
- No path, user name or other detail of the PC that took it.<br>
  Import from a neutral directory such as `C:\Azur Lane Mods`.
- Nothing outside the app's window: no window border, also not the 1-pixel border Windows draws around it.

### Writing them

- A user-facing text (a README, a doc in `Docs/`) is written or judged by a separate agent that first looks up rules for plain, concise writing.
