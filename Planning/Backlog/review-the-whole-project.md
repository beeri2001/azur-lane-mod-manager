# Review the whole project

- **Status:** Done (2026-11-09): unused code (2026-11-07), then workarounds and rarely used services; every workaround
  stays (user), and no service serves only a rare case. A later review is an item of its own
- **Origin:** user, 2026-10-28, after a workaround for a MAUI list (`ListItemNamer`) felt like bloat
- **Related:** [replace-collection-views.md](replace-collection-views.md)

## What

Go through the whole solution, both apps, the Api and the shared projects, looking for code that is not worth what it
costs: workarounds for a control or library that could be replaced instead, services that only exist for one rare
case, and code that is no longer used. Each find becomes a backlog item, or is removed straight away when it is small.

## Done

- **Unused code (2026-11-07):** the solution built with the analyzers for unused types, members, fields and `using`s,
  and a search for types and members nothing outside the tests refers to. No dead types or constants were found; one
  unneeded `using` was removed (the unused `Tween.ScaleTo` stays, as part of the tween's set of moves: user). Methods only the tests used are moved out of the code into spies in the
  tests, classes derived from the real ones (user): the catalog store's lookups and the metadata reader's check. Properties only the tests used,
  on objects the code creates (`ProgressChanged.HasEnded`, `ModMetadataFileReading.IsValid`), are extension properties
  in the tests instead. `AsyncRelayCommand.LastExecution` stays: a spy could only reach the running task if `Execute`
  were virtual.
- **Workarounds (2026-11-09):** each project searched for code around a control, MAUI or the platform, with the user
  deciding what goes. Everything stays:
  - Desktop app: the handler tweaks for the look (a fixed sidebar, no back arrow in the title bar, text fields without
    a frame, check boxes as wide as their box) and for drops (only the app's drop areas take a file); there is no other
    way to get them.
  - Desktop app: `ListItemNamer`, so a screen reader reads a list item by its name; the lists work otherwise (user).
    Removed 2026-11-16 with the move to .NET 11: MAUI 11 names a list item after its view's description.
  - Desktop app: the gestures (`GestureListener`) and dragging pages and lists with the mouse (`MouseDragScroller`):
    the games the app takes after scroll so, and their players are used to it (user).
  - Desktop app: `SectionNavigator` keeps the section pages' views (`HandlerDisconnectPolicy.Manual`), the fix for
    pages that lost their state.
  - Mobile app: the lower navigation bar in landscape (`App`), set on Android's own bar since MAUI's setting does not
    follow a turn; the bar's normal height was far too large there (user). The text fields without an underline,
    selectable labels, the details page's light status bar and its preview set on Android's image view stay as well.
- **Rarely used services (2026-11-09):** none found. The Api's services for fetched resources and the latest version,
  the drafts, `ProgressRefreshThrottle`, `AspectRatioView` and `PropertyTweener` are all in regular use.
