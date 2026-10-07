# Exceptions belong in the exception tag of a doc comment

- **Status:** Done (2026-09-27): the three found comments changed, the rule applies to new code
- **Origin:** user, 2026-09-26 ("the comment on a method shouldn't mention what causes it to throw in the summary, there is a specific tag for exceptions that the method can throw, with explanations available as well")
- **Related:** [compiler-warnings-and-ide-suggestions.md](compiler-warnings-and-ide-suggestions.md)

## What

A method's `<summary>` says what the method does. What makes it throw goes in one `<exception cref="...">` tag per exception,
with the reason as the tag's text. `IAzurLaneFileReader` and `IAzurLaneFileWriter` already do this.

## Existing comments changed (found 2026-09-26, fixed 2026-09-27)

- `ModLibraryStorage.SavePreviewAsync`: "anything else throws `InvalidDataException` and stores nothing" moved to an
  `<exception>` tag.
- `ModDirectoryLayout.GetRelativeFilePath`: "Throws `InvalidDataException` for a path that would leave the mod's directory" moved
  to an `<exception>` tag.
- `LocalModStorage.GetFilePath`: the same sentence, same fix.

## Judged and left as they are

- `IEventBus.Publish`: what happens when a handler throws is behaviour of `Publish` itself (it is caught and reported), not
  something `Publish` throws - correctly in the summary.
- `AsyncRelayCommand.ExecuteAsync`: "never throws: a failure is reported" is the same kind of behaviour statement, not an
  exception contract - correctly in the summary.

A repo-wide grep for "throws"/"Throws" phrasing in `///` comments found nothing else once these three were fixed.
