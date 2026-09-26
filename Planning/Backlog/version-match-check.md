# Version match check (apps and Api)

- **Status:** Idea, for later
- **Origin:** user, 2026-09-25
- **Related:** [update-check.md](update-check.md)

## What

The MobileApp and the DesktopApp must check that they are the same version as the Api they connect to, and stop with a
clear message on a mismatch, because the apps and the Api share models, routes and the storage layout and change
together.

## Open points

- The Api reports its version (the build commit, and maybe a separate contract version) from a small endpoint.
- Exact match versus a compatible contract version.
- Where the mismatch message offers the update (see [update-check.md](update-check.md)).
