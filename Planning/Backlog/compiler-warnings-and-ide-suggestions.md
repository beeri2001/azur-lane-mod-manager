# Resolve all compiler warnings and IDE suggestions

- **Status:** Done (compiler warnings 2026-09-25, IDE suggestions 2026-09-26)
- **Origin:** user, 2026-09-25

## Compiler warnings (2026-09-25)

A clean rebuild of every project listed 7 warnings, all in the mobile projects, plus 3 in the untouched desktop app
template.

- `NsdManager.ResolveService` (CA1422, deprecated from Android 34) is now only called below Android 34, and
  `RegisterServiceInfoCallback` is used from 34 up (verified on the phone, Android 16).
- The desktop app got an explicit `Microsoft.Maui.Controls` reference (MA002), `CreateWindow` instead of the obsolete
  `MainPage` setter (CS0618) and target SDK 36 in its manifest (XA4211).
- Suppressed with a reason next to it: `CS0114` and `BG8403` come from the generated Shizuku Java bindings and cannot be
  changed (`NoWarn` in `AzurLaneModManager.MobileApp.ShizukuAccess.csproj`).
- `TreatWarningsAsErrors` is on in `Directory.Build.props`, so a new warning fails the build.

## IDE suggestions (2026-09-26)

The `IDE...` hints the IDE shows are not printed by a normal build. They can be listed from the command line with
`dotnet format style <project> --severity info --verify-no-changes --report <directory>` (for the mobile projects with
`JavaSdkDirectory` and `AndroidSdkDirectory` set as environment variables). There were **227**:

| Rule | Hits | What was done |
|---|---|---|
| IDE1006 naming | 127 | Only in the generated Java bindings under `obj/` (Java names): switched off for `**/obj/**.cs` in `.editorconfig`. |
| IDE0290 use a primary constructor | 52 | Switched off: primary constructors are not used in this code base. |
| IDE0305 collection expression for `.ToList()` | 19 | Switched off: queries are materialised with `.ToList()` on their own line. |
| IDE0090 target-typed `new` | 13 | Switched off: a returned object keeps its type in view (`new DiscoveryResult(...)`). |
| IDE0028 `new()` to `[]` | 5 | Applied. |
| IDE0130 namespace vs folder | 4 | Switched off: the MAUI template files under `Platforms/` keep the template's namespaces. |
| IDE0330 use `System.Threading.Lock` | 3 | Applied (`EventBus`, `ApiDiscoveryService`, `ModSyncService`). |
| IDE0019 use pattern matching | 2 | Switched off: the `as` result is used outside the check. |
| IDE0062 make a local function static | 1 | Applied (`IsIn` in `TypedBundleFoldersFormat`). |
| IDE0270 simplify a null check | 1 | Applied (`??` with a throw in `ShizukuCommandRunner.StartProcess`). |

The choices are written down next to each rule in the new `.editorconfig` at the repository root. After the changes the same
command reports 0 suggestions for all seven projects. Along the way about 17 one-line methods that were still written as
`Method() => expression;` on one line were brought into the agreed form (the arrow at the end of the signature line, the
expression on the next line; the throwaway prototyping project was left out on purpose).

## Notes

- The IDE hints are informational only, so `TreatWarningsAsErrors` does not cover them. They could be enforced too, by setting
  `EnforceCodeStyleInBuild` and raising chosen rules to `warning` in `.editorconfig`; not done, it would make edits stricter.
- Do not mark the generated bindings as `generated_code = true` in `.editorconfig`: the compiler then treats them as
  auto-generated, switches their nullable context off and fails the build (CS8669, a warning that warnings-as-errors turns
  into an error).
