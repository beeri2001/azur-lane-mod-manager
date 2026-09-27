# Exceptions belong in the exception tag of a doc comment

- **Status:** To do (a sweep of the existing comments); the rule applies to new code from now on
- **Origin:** user, 2026-09-26 ("the comment on a method shouldn't mention what causes it to throw in the summary, there is a specific tag for exceptions that the method can throw, with explanations available as well")
- **Related:** [compiler-warnings-and-ide-suggestions.md](compiler-warnings-and-ide-suggestions.md)

## What

A method's `<summary>` says what the method does. What makes it throw goes in one `<exception cref="...">` tag per exception,
with the reason as the tag's text. `IAzurLaneFileReader` and `IAzurLaneFileWriter` already do this.

## Existing comments to change (found 2026-09-26)

- `ModLibraryStorage.SavePreviewAsync`: "anything else throws `InvalidDataException` and stores nothing"
- `ModFolderLayout.GetRelativeFilePath`: "Throws `InvalidDataException` for a path that would leave the mod's folder"
- `LocalModStorage.GetFilePath`: the same sentence
- `IEventBus.Publish`: what happens when a handler throws is behaviour, so it stays in the summary; whether the method itself
  throws is what the tag is for
- `AsyncRelayCommand.ExecuteAsync`: "never throws: a failure is reported" is behaviour of the method too, so it stays in the
  summary

The last two are here to be judged when the sweep is done, not necessarily changed.
