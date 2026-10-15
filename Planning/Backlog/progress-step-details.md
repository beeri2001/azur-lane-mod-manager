# Show what a job is working on in the progress window

- **Status:** Done (2026-10-15): a line under each job's bar says what it works on right now; checked on MuMu (an
  install or uninstall there is over too quickly for the line to show)
- **Origin:** user, 2026-10-09 (the mockup's detail line under each job's bar)
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md), [central-progress-service.md](central-progress-service.md), [review-all-texts.md](review-all-texts.md)

## What

The mockup of the progress window has a third line under each job's bar, saying what the job works on right now:
"Downloading Belfast · Live2D", "Writing painting/enterprise_tex". The window built in step 4 of the UI redesign showed
the title, the count ("3 of 7 files") and the bar, but not this line, because the progress service could not tell it.

## Built (2026-10-15)

**The progress service reports facts per step:**

- `ProgressGroup.AddStep(modId, filePath)`: a step may name the file it works on. `ModInstaller` passes each file's
  game path (`ModFile.TargetPath`) when it plans the steps of an install or uninstall.
- A step's snapshot (`ProgressStepSnapshot`) also carries the kind of the group it is in (`GroupKind`), which says what
  the step does: a step in the sync's `Downloads` group downloads, one in an `Uninstall` group removes a file. So steps
  need no kind of their own.
- `ProgressSnapshot.CurrentStep`: the first step in progress, or null (before the first step and between two). When
  several are in progress (the sync downloads a few files at once), the first of them: a group's own steps first, then
  those of its nested groups, in the order they were added.

**The window:**

- `IProgressTexts.DescribeDetail` turns the current step into the line; the mobile app's `ProgressTexts` has a text
  per group kind (texts in `DisplayableText.Progress`, still to be reviewed, see [review-all-texts.md](review-all-texts.md)):

  | Job | Line |
  |---|---|
  | Sync, fetching the mod list | Fetching the mod list |
  | Sync, updating the catalog | Updating the library |
  | Sync, downloading a preview or a file | Downloading Belfast · Maid |
  | Install, writing a file | Writing painting/belfast_tex |
  | Uninstall, or a mod an install replaces | Removing painting/belfast_tex |
  | Check of the installed mods | Checking Belfast · Maid |

  Downloads name only the mod, as in the mockup. A file's path leaves out the `AssetBundles/` every mod file starts
  with. A line that needs the mod's name is null while the name is not known yet.
- `ProgressEntry.DetailText`, a small grey line under the bar. Between two steps there is nothing new to say, so the
  line keeps its last text. It is hidden before the first step. When the job is done it says "Done" instead of
  disappearing, and the count keeps its last value ("216 of 216 files") rather than also saying "Done" (user,
  2026-10-15: the double "Done" looked odd). A job that never showed a line does not get one then; its count says
  "Done", as before. The minimised pill shows only the bars, as before.
- **The last count:** the window used to notice a job's end only when the service no longer listed it, so a refresh
  that folded the last step and the end together left the count one short (user: "It just ended on 234/235"; another
  time it did reach "63/63"). The end event now carries the job's last snapshot (`ProgressChanged.FinalSnapshot`), and
  the window finishes the entry from it; its refresh shows only the running jobs.
- **Flicker:** the line changes with every refresh, however quickly the steps go. A minimum time per text (0.5 s) was
  built first and taken out again (user, 2026-10-15: "I think I prefer it actually showing how quickly it's going
  through things, so just update with every call").

**Checked:** the progress service's tests (`CurrentStep`, the step's file and group kind). On MuMu (Release build) a
sync from 25 to 38 mods: the user, watching it, "Seems to be working nicely". Installing and uninstalling a mod of 1
and of 7 files on MuMu: too quick for the line (user: "Seems like that is too quick, so it can't show a progress
line"); the window slides in when the install is at "6 of 7 files" and shows "Done" right after, so the line only
shows for jobs that take longer, such as a mod with many or large files.
