# DesktopApp

## Role

Frontend for the mod catalog. Used to import, change and manage mods. Talks to the `Api`, which will
normally be running on the same machine. See [architecture-overview.md](architecture-overview.md).

## Current state

`AzurLaneModManager.DesktopApp` is a MAUI project, but its `.csproj` currently only declares
`<TargetFramework>net10.0-android</TargetFramework>` - it builds as an Android app today, not a Windows
desktop app. This is scaffold left over from `dotnet new maui` and does not match its intended role.

## Open questions

- Actual target platform(s): MAUI multi-targeted to add `net10.0-windows10.0.x` (keeping it a MAUI app,
  potentially still Android-buildable too), vs. a dedicated Windows UI stack (WinUI/WPF) instead of MAUI
  for the desktop frontend. Needs a decision before any real desktop UI work starts.
- How it talks to the Api: direct HTTP client assumed (see [architecture-overview.md](architecture-overview.md)'s
  sync model open questions) - not yet designed.
- Whether it needs to handle the Api being on a different device at all (the "usually same device" framing
  implies this is a secondary case, not the primary design target).
