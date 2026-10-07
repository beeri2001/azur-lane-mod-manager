# Tests for the Api's draft endpoints (to become real tests)

- **Status:** Done (2026-09-30): the checks are tests in `Tests/AzurLaneModManager.Api.Tests` (37 tests), except the
  MuMu sync run and a commit whose database write fails
- **Origin:** user, 2026-09-26 ("note down the tests you have created for this now, just what they do")
- **Task plan:** [Integration tests for the Api](../Tasks/tests-api.md)
- **Related:** [automated-tests.md](automated-tests.md), [import-and-remove-through-the-api.md](import-and-remove-through-the-api.md), [api.md](../api.md) ("Drafts: uploading and deleting mods")

## What this is

While building the draft endpoints (`POST /mods/drafts`, `PUT /mods/{id}/draft/files/...`, `PUT /mods/{id}/draft/preview`,
`POST /mods/{id}/draft/commit`, `DELETE /mods/{id}/draft`, `GET /mods/drafts`, `DELETE /mods/{id}`) a scratch client ran
62 checks against a real Api with a scratch data directory. This lists what they check, so they can be written as xUnit
tests when the test project exists. Suggested shape: an in-process Api (`WebApplicationFactory`) with a temporary data
directory per test, and the request classes from Core (`StartModDraftRequest`, ...) as the client. A test that restarts the
Api creates a second factory over the same directory.

## The checks

**The whole flow with real mods** (needs the test library: skins and loading backgrounds, read with the formats in
`AzurLaneModManager.Importing`; in a real test a few small generated mods do the same job)
- Every mod is started, all its files are sent at the same time, its preview is sent when it has one, and it is committed;
  each file's hash in the answer equals the client's own hash, and the commit answers 201 with the mod under the draft's id.
- `GET /mods` lists all of them; every file downloads with the hash the catalog says, and that equals the source file's
  hash; the preview is served and has the size of the source image.

**Starting a draft**
- A name that already exists answers 409; so does a name that another draft is using.
- No name (only spaces), no files, a game path that leaves the mod's directory (`AssetBundles/../../outside`), and the same path
  twice (also with different letter case) each answer 400.

**Sending files**
- A file that was not announced answers 400; an announced one answers 200.
- Sending a file again replaces it, and the path matches ignoring letter case.
- A preview for a draft that did not announce one answers 400. A preview that is not PNG or JPEG answers 400 and leaves nothing
  in the mod's directory.
- A 100 MB file uploads with the right hash and length (more than the server's default request limit), and the mod commits.

**Committing**
- With a file missing (or the announced preview missing) the commit answers 409 and names what is missing.
- With everything there it answers 201; after that a file for the same draft answers 404 and a second commit answers 404.
- An unknown draft id answers 404.

**The draft list** (`GET /mods/drafts`)
- It is empty at the start.
- An open draft shows what was announced (name, paths, preview announced), what has arrived (paths, hashes, lengths), the
  preview state, and a recent last-activity time.
- Committed and cancelled drafts are not in it.
- A draft found again by name after "losing" its id: the missing file is visible (announced minus received), sending it and
  committing works, and the draft leaves the list.

**Drafts and mods never mix** (a draft's id is the id its mod will get, so the two must not reach each other; both
directions are checked with ids of the other kind)
- The mod endpoints cannot see a draft: `GET /mods/{id}`, `GET /mods/{id}/preview` and `GET /mods/{id}/files/{fileId}` with
  a draft's id answer 404; `GET /mods` does not list a draft; `DELETE /mods/{id}` with a draft's id answers 404 and the
  draft is still in `GET /mods/drafts`.
- The draft endpoints cannot touch a committed mod: sending a file, sending a preview, committing and cancelling with a
  committed mod's id all answer 404, and the mod is still served by `GET /mods/{id}`.
- Also worth a test: the same holds right after the switch, when a draft has just been committed (its id now belongs to a
  mod, and the draft endpoints answer 404 for it: covered by "a file for a committed draft gives 404" and "committing
  twice gives 404").

**Cancelling and deleting**
- Cancel answers 204 and deletes the mod's directory with what was received; cancelling again answers 404.
- Deleting a mod answers 204, deletes its directory, and it is gone from `GET /mods/{id}` (404); deleting it again answers 404.

**Persistence (a manual run with curl, not in the client; drafts are in the catalog database)**
- A draft with one of two files sent survives an Api restart: same id, the same received file with the same hash and
  length, the other file still not received.
- After the restart the second file is accepted and the commit works; the draft is gone from `GET /mods/drafts` and the mod
  has both files.

**Stale directories (manual run with curl, not in the client)**
- A draft's directory and a mod's directory, both with old files, are not listed by `GET /stale-directories`; a directory that no
  mod and no draft points to is listed. (`DELETE /stale-directories` uses the same rule; a test should check it deletes
  only the orphan.)

**Drafts stay out of the sync (device run on MuMu, `draft-sync-device-test.sh` in the scratchpad)**
- A catalog filled only through the draft endpoints syncs to the app like an imported one (5 mods, 11 files), and a draft
  that is still open is not in the app's library.

## Not checked yet (worth adding)

Now covered by the tests:

- Two files of one draft arriving at the same time both end up marked as received.
- After a commit the database holds the mod and no draft with that id (checked right after the commit, not "at any time").
- The commit while a file of the same draft is still being received answers 409 (checked on `ModDraftService`, where
  the busy state lives).
- Cancelling while a file is being received answers 409 (the same way).

Also added: a `Range` download answers 206 with that part, a JPEG preview is stored as `preview.jpg`, and on Windows a
mod or stale directory with a file held open is refused (409, or listed under `Failures`) while the catalog stays as it
was. The large file is 40 MB instead of 100 MB, and runs on the in-process test server, which has no request body limit:
it proves the hashing and storing of a big body, not that Kestrel's limit is lifted.

Still not covered:

- A commit that fails halfway (the database write fails) leaves the draft as it was, and the mod does not exist. There
  is no clean way to make the database write fail without changing the production code.

## Not a repo test

The MuMu run above needs Android; see [automated-tests.md](automated-tests.md), "What does not convert".
