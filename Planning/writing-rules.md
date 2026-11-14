# Writing rules

The rules for every text a user reads: the texts the apps show, and the Markdown files (the READMEs and the docs in `Docs/`).<br>
Set by the user.<br>
Apply them to new texts and to texts that are changed.

## Every text

1. No "the" (nor "a", "this") where the text reads well without it: "Opening the mod library" becomes "Opening mod library".
2. Short is good: say what happens, not how ("Syncing mods", not "Syncing to the mod server").
3. "Mod server", never "Api" or "server" alone.
4. "Directory", never "folder" (for now).
5. "Tap" in the Android app, "click" in the desktop app.
6. Sentence case: only the first word and names (Azur Lane, Shizuku) start with a capital.
7. No code names, exception messages or file names the user never sees.
8. No emojis.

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

## Markdown files

### Wording

1. "Phone or Android emulator" (later in the same text "phone or emulator"), never only "phone": many players use an emulator.
2. Separate statements are separate sentences, each starting on a new line, not one long sentence joined with commas and semicolons.<br>
   A line that the next one follows directly ends with `<br>`: GitHub shows a plain line break in a file as a space.<br>
   A blank line starts a new paragraph.
3. Write as a person would: plain prose, "you", active voice.<br>
   No stock headings ("How it works"), no bold label at the start of every bullet, no repeated sentence openings.
4. Feature lists are short bullets, one feature each, ending with a full stop ("Importing mods / mod directories."), not a description of every option.
5. The apps are "the desktop app" and "the Android app", never "the mobile app": the Android app also runs on an emulator.
6. The apps are only released on GitHub (perhaps also through winget for the desktop app).<br>
   The Android app is an APK the user installs by hand.<br>
   Never mention the Play Store.
7. No disclaimer, and no licence of the project's own (yet).<br>
   Third-party licences are linked through the credits' directory, `Docs/Credits/`.
8. UI names are bold and written exactly as the app shows them, pages too (**Home**, **Settings**, **Mod library**).
9. The author is "I", never "we": the project has one developer.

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
