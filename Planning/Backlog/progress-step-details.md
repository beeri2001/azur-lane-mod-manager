# Show what a job is working on in the progress window

- **Status:** To do, after the progress window (step 4 of the UI redesign)
- **Origin:** user, 2026-10-09 (the mockup's detail line under each job's bar)
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md), [central-progress-service.md](central-progress-service.md)

## What

The mockup of the progress window has a third line under each job's bar, saying what the job works on right now:
"Downloading Belfast · Live2D", "Writing painting/enterprise_tex". The window built in step 4 shows the title, the count
("3 of 7 files") and the bar, but not this line, because the progress service cannot tell it yet.

## What it needs

- **Facts per step from the service.** A step snapshot (`ProgressStepSnapshot`) holds only its state and, for most
  steps, the mod's id. For the line the step also has to say what it does to which file: for example its kind (a
  download, a write, a removal) and the file's path in the game. Services keep reporting facts; the app turns them into
  text (see the rule in `CLAUDE.md`).
- **The sync and `ModInstaller` report them** when they plan their steps (they already pass the mod's id).
- **The window:** a `DescribeDetail` on `IProgressTexts` (null when there is nothing to say), a `DetailText` on
  `ProgressEntry`, and a small grey line under the bar that hides while it is null. The current step is the one in
  progress, or the last one done.
- **Names:** "Belfast" needs the mod's name from the catalog; the app's texts can look it up by the mod's id. The same
  would let a job's title name its mod ("Installing Enterprise · Wedding" instead of "Installing a mod").

## Open points

- How often the line may change before it flickers: a sync downloads many small files quickly.
- Whether the minimised pill stays without details (decided for now: bars only).
