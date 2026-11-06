# Continue an unfinished upload where it stopped

- **Status:** Done (2026-10-21)
- **Origin:** user, 2026-10-18, while building the import's unfinished uploads
- **Related:** [../desktop-app.md](../desktop-app.md) (step 3, the import, parts 5 and 6), [../importer.md](../importer.md)

## What

A failed mod is kept on this PC and can be checked and uploaded again, also after a restart (step 3, part 6). Uploading
it again sends the whole mod as a new draft: the draft a failed upload left on the mod server is dropped first, even
when most of its files had arrived.

Decided (user, 2026-10-21): continue such a draft instead: the mod server lists which files arrived, with their
hashes, and the app sends only the rest, from the kept mod's source paths on this PC. A file that arrived but differs on
this PC now (its hash) is sent again; a file that is gone on this PC fails the upload as now ("one of its files could
not be read"). Step 7.8 of [../desktop-app.md](../desktop-app.md).

The mod server's draft list (`GET /mods/drafts`) already gives each announced file's hash once it arrived. A draft's
details are fixed when it starts, though, and the user can change the mod in the review before uploading it again.
Decided (user, 2026-10-21): the Api gets a way to change a draft's details, so even then only the missing or changed
files are sent.

## Plan (two commits)

1. The Api: `PUT /mods/{modId}/draft` with a `ModDraftStart` changes a draft's details, checked as a start is (a new
   name must not be a mod's or another draft's, and renames the draft's directory). The files still announced keep
   what arrived, new ones are announced as missing, and the ones no longer announced go with what arrived for them; a
   preview or card image no longer announced is deleted. Refused while a file arrives or the draft is committed.
2. The desktop app: a failed mod keeps its draft (unless the mod server could not be reached to say so). Its next
   upload finds the draft, sends the current details, then only the files that are missing or whose SHA-256 on this PC
   differs from what arrived, and the preview and card image again. The kept drafts are not listed as unfinished
   uploads, and a mod's own draft does not make its name taken in the review.

## Done

1. The Api: `PUT /mods/{modId}/draft` as planned. A change and a commit claim the draft before they check for a file
   arriving, and read it under the claim; an upload reads the draft again inside its request, so it never writes into
   the directory of a name the draft no longer has. A change also deletes what only partly arrived for a file no longer
   announced, and a commit checks that the library holds everything the draft says arrived.
2. The desktop app: every failed upload that started a draft keeps it, also when the start's answer never arrived (the
   app chose the id). The next upload to that mod server sends the details with `ModDraftClient.UpdateAsync`, reads
   what arrived from the drafts list (when that cannot be read, every file is sent), and skips a file whose SHA-256 on
   this PC is what arrived; the Api now writes a file under a name of its own until all of it arrived, so what it
   lists as arrived is never cut off by a later transfer that broke. A draft that is gone (dropped on another PC) is
   started again under its id; one that was committed, by an upload whose answer never arrived, counts as uploaded.
   `UnfinishedUploadService` leaves out the kept drafts, and the review leaves the drafts of its own mods out of the
   taken names. The drafts are no longer dropped when the mods are checked again, so `FailedUploadStore` lost
   `ClearLeftDraftAsync`. A forgotten failed upload's draft is listed among the unfinished uploads, to drop there.
   Left as they are: a mod imported again from its directory, instead of checked again, still finds its draft's name
   taken; a draft is only continued on the mod server at the address it was left at; and a mod in the same review that
   takes the old name of another mod's kept draft is refused when it is uploaded before that one.
