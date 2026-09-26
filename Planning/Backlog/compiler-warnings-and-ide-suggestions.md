# Resolve all compiler warnings and IDE suggestions

- **Status:** Compiler warnings done (2026-09-25); IDE suggestions still open
- **Origin:** user, 2026-09-25

## Done

A clean rebuild of every project listed 7 warnings, all in the mobile projects, plus 3 in the untouched desktop app
template.

- `NsdManager.ResolveService` (CA1422, deprecated from Android 34) is now only called below Android 34, and
  `RegisterServiceInfoCallback` is used from 34 up (verified on the phone, Android 16).
- The desktop app got an explicit `Microsoft.Maui.Controls` reference (MA002), `CreateWindow` instead of the obsolete
  `MainPage` setter (CS0618) and target SDK 36 in its manifest (XA4211).
- Suppressed with a reason next to it: `CS0114` and `BG8403` come from the generated Shizuku Java bindings and cannot be
  changed (`NoWarn` in `AzurLaneModManager.MobileApp.ShizukuAccess.csproj`).
- `TreatWarningsAsErrors` is on in `Directory.Build.props`, so a new warning fails the build.

## Open points

The analyzer/IDE suggestions (the `IDE...` hints that only the IDE shows, not the command-line build): collect them in the
IDE and go through them.
