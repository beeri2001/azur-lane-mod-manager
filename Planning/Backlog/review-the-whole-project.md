# Review the whole project

- **Status:** Open: not planned yet
- **Origin:** user, 2026-10-28, after a workaround for a MAUI list (`ListItemNamer`) felt like bloat
- **Related:** [replace-collection-views.md](replace-collection-views.md)

## What

Go through the whole solution, both apps, the Api and the shared projects, looking for code that is not worth what it
costs: workarounds for a control or library that could be replaced instead, services that only exist for one rare
case, and code that is no longer used. Each find becomes a backlog item, or is removed straight away when it is small.

## Open points

- When: after the desktop app's branch is done, before sharing the apps with others.
- How: project by project, with the user deciding what goes.
