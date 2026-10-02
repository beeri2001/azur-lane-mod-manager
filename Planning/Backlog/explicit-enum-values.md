# Explicit, grouped values for every enum

- **Status:** To do; new enums follow the rule already (the importer's plan types, 2026-10-02)
- **Origin:** user, 2026-10-02 ("for all (new) enums, give them explicit values, grouped by the kind of items they are.
  Leave gaps in between groups. This way, changes later on don't need to break older serialization.")
- **Related:** [doc-comment-style.md](doc-comment-style.md)

## What

Every enum member gets an explicit value. Members are grouped by what kind of item they are, each group in a
`#region`, with a gap in the numbers between groups (10, 11, 12 for the first group, 20, 21 for the next, ...), so a new
member can be added to its group later without renumbering anything that is already stored or sent.

The importer's `ModLayout`, `ManualReviewReason`, `ImportIssueKind` and `ImportIssueReason` already follow it.

## To do

Go through the existing enums (Core, Data, Api, the apps) and give them explicit values. Check first which ones are
stored or sent as numbers (the catalog database, the Api's JSON), since changing an existing value breaks data that is
already stored: there, keep the current numbers and only make them explicit.
