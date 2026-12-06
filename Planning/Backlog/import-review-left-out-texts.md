# "Left out" means two things in the import review

- **Status:** Open
- **Origin:** found 2026-12-03, while writing the feature pages
- **Related:** [review-all-texts.md](review-all-texts.md)

## What

- **Two counts of "left out".** The subtitle says "10 mods found · 2 left out", and the chip below it "0 left out". The
  first counts files and directories in none of the mods (`DisplayableText.Import.Found`), the second the mods the user
  leaves out (`DisplayableText.Import.ExcludedCount`). Seen in the app.
- **"Not recognized" says too much.** Its hint is "Unknown to the app. Check that nothing needed is among them." The
  group also holds archives, damaged bundles, files that could not be read and second copies of a game file
  (`ImportPlanBuilder`), which the app does know. Read in the code.

## Open points

- A different wording for one of the two counts, for example naming the files in the subtitle.
- A hint that fits everything in the group, or another group for the files the app knows but cannot use.
- A separate AI that reads [../writing-rules.md](../writing-rules.md) writes or reviews the new texts.
