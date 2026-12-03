# "Left out" means two things in the import review

- **Status:** Built (2026-12-03), first line seen in the app, hint not seen yet
- **Origin:** found 2026-12-03, while writing the feature pages
- **Related:** [review-all-texts.md](review-all-texts.md)

## What

- **Two counts of "left out".** The subtitle says "10 mods found · 2 left out", and the chip below it "0 left out". The
  first counts files and directories in none of the mods (`DisplayableText.Import.Found`), the second the mods the user
  leaves out (`DisplayableText.Import.ExcludedCount`). Seen in the app.
- **"Not recognized" says too much.** Its hint is "Unknown to the app. Check that nothing needed is among them." The
  group also holds archives, damaged bundles, files that could not be read and second copies of a game file
  (`ImportPlanBuilder`), which the app does know. Read in the code.

## Done

- The first line counts "files left out" (chosen by the user, 2026-12-03). Directories count as files in it.
- The hint of "Not recognized" covers unknown files and files that cannot be used.
