# Version match check (apps and Api)

- **Status:** Idea, for later
- **Origin:** user, 2026-09-25
- **Related:** [update-check.md](update-check.md)

## What

The MobileApp and the DesktopApp must check that they are the same version as the Api they connect to, and stop with a
clear message on a mismatch, because the apps and the Api share models, routes and the storage layout and change
together.

## Decided (user, 2026-10-16)

- When the Api tells an app its version does not match, the app tells the user to update the app they are using.
- There is no way to update an app yet (see [update-check.md](update-check.md)), so for now the message only says so.
- The Api does not have to enforce the match on every call for now.

## Open points

- The Api reports its version (the build commit, and maybe a separate contract version) from a small endpoint.
- Exact match versus a compatible contract version.
- When the app checks: when it finds the Api, or before each sync.
