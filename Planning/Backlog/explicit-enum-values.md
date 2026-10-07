# Explicit, grouped values for every enum

- **Status:** Done (2026-10-07): every enum has explicit, grouped values
- **Origin:** user, 2026-10-02 ("for all (new) enums, give them explicit values, grouped by the kind of items they are.
  Leave gaps in between groups. This way, changes later on don't need to break older serialization.")
- **Related:** [doc-comment-style.md](doc-comment-style.md)

## What

Every enum member gets an explicit value. Members are grouped by what kind of item they are, each group in a
`#region`, with a gap in the numbers between groups (10, 11, 12 for the first group, 20, 21 for the next, ...), so a new
member can be added to its group later without renumbering anything that is already stored or sent.

The importer's `ModLayout`, `ManualReviewReason`, `ImportIssueKind` and `ImportIssueReason` already follow it.

## Done (2026-10-07)

**What is stored or sent as a number:** only `ModInstallStatus`, which EF Core stores as an integer in the phone's
catalog database (`ModInstallState.Status`). It keeps its old values 0 to 5, now written out and grouped (settled,
in progress). Because those values have no gaps, its summary says that a new member starts at 10 in the first group and
at 20 in the second. The others are safe to renumber:
- The Api's JSON sends enums by name (`JsonStringEnumConverter` in `ApiJson`).
- `ThemeChoice` is saved by name in the preferences.
- `SkinSubType` is stored as its text value (`ModConstants.SkinSubCategories`).
- The rest only live in memory.

**Renumbered from 10, in groups:** `EventDelivery`, `SkinSubType`, `ModInstallActivity`, `ShizukuLaunchTarget`,
`ShizukuState`, `ModListStatus`, `ApiDiscoveryState`, `ModSyncState`, `BundleType` and the private `ListedEntryType`.
`ThemeChoice`, `ModImportOutcome`, `FileKind` and the importer's plan enums already followed the rule. The order by
value is unchanged, so `Enum.GetValues` (the state filter's chips) lists them as before.

**0 is no longer a member.** For an enum that now starts at 10, `default` is not one of its values, so a field must not
rely on its default value. One field did: `ModListItem._activity`, which assumed `default` meant
`ModInstallActivity.None`. It now sets `ModInstallActivity.None` explicitly. The other enum fields and properties were
already set in their constructors or initializers.
