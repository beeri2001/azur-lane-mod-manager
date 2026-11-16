# AzurLaneModManager: rules for Claude Code

This file is for Claude Code sessions working in this repository. It holds the rules the code must follow, and how a
session works on a task.

## The solution

- All code is in `AzurLaneModManager/`, next to the solution `AzurLaneModManager.sln`; the project paths below are
  inside it. `Planning/`, `Scripts/` and the docs stay in the repository root.
- `Shared/*` (the projects both apps or the Api use) and `Api/AzurLaneModManager.Api`: plain `net11.0`, except
  `Shared/AzurLaneModManager.Ui`, the MAUI code both apps share (Android and Windows).
- `MobileApp/*`: `net11.0-android` (MAUI). Needs the Android SDK and a JDK.
- `DesktopApp/*`: the desktop client.
- `Planning/`: design docs; `Planning/Backlog/` holds one file per backlog item with a `README.md` index;
  `Planning/Tasks/` holds the technical plans worked out for larger tasks.
- `Directory.Build.props` sets `TreatWarningsAsErrors=true`: a single warning fails the build. Suppress a specific
  warning only where it is raised, with a comment saying why. It also generates the documentation file, so a doc comment
  whose cref or param tag points at nothing fails the build.
- The mod catalog and the desktop app's failed uploads are migrated: a change to their tables needs a migration
  (`dotnet ef migrations add <Name> --project <the Data project>`, after `dotnet tool restore`), never a raised version.
  The ship catalog is recreated instead, and raises its version in `DatabaseSchemas`.
  A committed migration is never edited, removed or generated again (a file that had it would not get the change); a
  correction is a new migration. Read every generated migration before committing it: one that drops a table or column
  fails the tests until the drop is added to that database's `ApprovedDrops`, after checking nothing needed is lost.

## Working on a task

- When a task has a plan in `Planning/Tasks/`, read it fully before starting. Its "Decisions" section is settled: do not
  change those decisions. If something in the task is unclear, contradicts the code, or needs a design decision the file
  does not make, stop and ask instead of guessing.
- Every commit must build on its own (not only the last one), and no commit contains temporary logging, experiments or
  commented-out code.
- Finish with the task's "Done when" checks passing and zero warnings, then report what you did, anything you could not
  do, and any open question.

## Tests and data

- Tests never touch real data: every test uses its own temporary directory (and deletes it afterwards), never the
  user's data directory, `%LocalAppData%`, or a path from `appsettings.*.json`. When a test starts the Api, it must set
  the data directory itself and the test must fail rather than fall back to a default location.
- Tests must not depend on timing luck: no `Task.Delay` to "wait long enough"; use signals (`TaskCompletionSource`,
  `SemaphoreSlim`) to order concurrent steps.
- A test that used a SQLite database clears only that database's connection pool before deleting it
  (`CatalogConnectionPool.Clear`), never `SqliteConnection.ClearAllPools()`: test classes run in parallel, and clearing
  every pool closes the connections other tests are still using.
- Every commit passes all tests: `Scripts/validate-commit.ps1` builds the commit and runs them. A test may only be
  skipped for a known bug that has a backlog item, written as
  `Skip = "Bug (Planning/Backlog/<item>.md): <what is wrong>"`; the script fails on any other skip attribute, and on a
  backlog item that does not exist. Tests that only work on one platform skip themselves with `Assert.SkipUnless`.

## C# style

- No primary constructors and no positional records. Declare the fields or properties and write a normal constructor.
- No property patterns (`x is { Task.IsCompleted: false }`); write the explicit checks (`x is not null && !x.Task.IsCompleted`).
- A directory is called a directory, never a folder, in names, comments and docs (like .NET's `Directory`).
- No abbreviations in names (`directoryPath`, not `dirPath`). Fields are `_camelCase`; async methods end in `Async`.
- Type names say their role, the same way across the solution: a feature's stateful service ends in `Service`
  (`ThemeService`); a single-purpose tool is named for what it does (`ApiAddressParser`, `ApiIdentityChecker`,
  `ShippedApiLauncher`); a database or settings store ends in `Store`, a directory of files in `Storage`
  (`ModLibraryStorage`, `LocalModStorage`). One implementation of an interface among several is named by
  what it runs on, as a prefix (`ShizukuAzurLaneFileReader`, `MulticastApiBrowser`, `MobileApiDiscovery`), never with an
  underscore suffix. No `Utility` or `Helper` names.
- Explicit types instead of `var`. `new TypeName(...)` rather than target-typed `new(...)` for a returned object.
- In a constructor, first the assignments that copy a parameter, then one blank line, then the values it calculates.
- Member order in a type: fields and properties, then methods, then nested types. Public above private within each group.
- A method or local function whose body is one expression or one statement is expression-bodied, with `=>` at the end
  of the signature line and the body on the next line, indented:
  ```csharp
  public Task CloseAsync() =>
      _navigationService.CloseModalAsync<ShizukuViewModel>();
  ```
  Bodies with two or more statements stay blocks. Constructors stay blocks.
- LINQ, over the database and in memory: query syntax, a singular range variable (`from mod in database.Mods`),
  separate `where` clauses instead of `&&`, and materialize (`ToListAsync()`, `ToList()`) on its own line after building
  the query. A single call without a chain (`mods.Any(...)`) stays method syntax.
- Prefer named local functions over multi-line lambdas; short one-expression lambdas are fine.
- Utilities are instance services (a class with instance methods, registered and passed in through the constructor), not
  static classes. Static classes are for constants and for the nested `Factory` classes.
- Use `nameof()` when a string names a code element.
- Do not index the same array position repeatedly (`parts[0]` ... `parts[0]`): read it once into a named local.
- Fixed lookups (codes to values, known names) are `readonly` dictionary or set fields, not switch helper methods; a
  short text code that is compared in several places is parsed once into a private enum.
- Never `async void`, and never discard a task with `_ = SomethingAsync();`. Background work that is not awaited is
  `Task.Run(...)` with the try/catch inside the delegate.
- Do not write which thread a method must be called from in comments or names. A method that really needs the main
  thread checks it and throws `InvalidOperationException`.
- Doc comments: what makes a method throw goes in `<exception cref="...">` tags, not in the `<summary>`. Refer to code
  with `<see cref="..."/>` and to parameters with `<paramref name="..."/>`; no `<c>` and no `&lt;`/`&gt;` placeholders.
- Comments (`//` and `///`) are not wrapped at a fixed width: each line holds one sentence. Only a sentence longer than
  about 170 characters wraps, at about 160, and its continuation line gets one extra space after the `//` or `///`:
  ```csharp
  /// Reads the files.
  /// A sentence that runs on for well over a hundred and seventy characters is the only kind that is wrapped, and the
  ///  line that continues it starts with one extra space.
  ```
- Every enum member has an explicit value. Members are grouped by kind, each group in a `#region`, with a gap in the
  numbers between groups (10, 11, ... then 20, ...), so new members never renumber stored or sent values.
- Services report facts (enums, typed values, typed exceptions), never UI text or display decisions; the view model
  decides what is shown. Never show an exception's `.Message` in the UI.
- "Only one at a time" logic: one non-throwing `TryEnter`-style primitive, named wrappers per failure policy, and core
  operations that know nothing about the gate. No "already holds the lock" bool parameters.
- Colours live only in `AzurLaneModManager.Ui.Theme.AppPalette`.

## Docs

- Every text a user reads (the apps' texts, the READMEs, `Docs/`) follows `Planning/writing-rules.md`.
- When a task finishes a backlog item or changes its state, update its file in `Planning/Backlog/` (status and what was
  done) and its row in `Planning/Backlog/README.md`. Keep `Planning/*.md` in line with what the code now does.

## Commit messages

- The first line is one complete sentence in the past tense, ending with a period, saying **what** changed (the result),
  not how the work was done: "Added xUnit tests for the event bus and the commands." not "Add tests" and not
  "Wrote tests by converting the scratch checks".
- That sentence starts with the thing that was added or changed, named as what it is, then a colon, then what it does
  for the user: "Added the character catalog (TB, Navi, the Explorer): mods for these characters, not ships, are
  imported as one character painting per character." The kind of thing comes before its name ("a new fetchable
  resource: `characters.json`"), so a reader who does not know the name still knows what it is. A change to existing
  behaviour reads "<thing> now does X, instead of Y"; a removal reads "Removed …".
- Plain, everyday wording ("characters that aren't ships", not "characters that are no ships").
- A commit with more than one distinct piece gets a blank line and then a bullet list, one short bullet per piece.
  Identifiers (types, methods, routes, file names) go in single backticks. The last bullet is a `Docs:` or `Backlog:`
  line when planning docs changed (one line, also when both changed). A pure refactor says "No behaviour change: …". A small single-purpose commit is just the one line.
- A commit that fixes a fault in something already committed names, in its message, the full hash of the commit that
  introduced the fault (or the original functionality it corrects), so the history shows each mistake and its fix. The
  hash goes on a line of its own after the first line, never in the first line, and that line describes the mistake
  the earlier commit made: "Fixes the fault introduced in <full hash>, which <what that commit did wrong>.", followed
  by the bullet list if there is one. The first line still says the result of the fix.
- No trailers of any kind: no `Co-Authored-By`, no `Claude-Session`, no other attribution.
