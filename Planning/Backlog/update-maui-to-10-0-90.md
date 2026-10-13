# Update MAUI from 10.0.20 to 10.0.90 (the mod library's scrolling stops by itself)

- **Status:** To do, on a branch of its own, after the mobile UI redesign's current changes (user, 2026-10-13)
- **Origin:** user, 2026-10-13 ("Scrolling through the mod-library seems odd, it constantly stops at random, a bit after I've already stopped touching the screen")
- **Related:** [library-header-height.md](library-header-height.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [staggered-card-loading.md](staggered-card-loading.md)

## Why

On the phone the mod library's list stops by itself: the user swipes, lets go, and a moment later the list stands
still where it should have glided on. It happens constantly and at no fixed place. The user thinks it was there
before the changes of 2026-10-13 as well.

It is a bug in MAUI 10.0.20, the version every project is built with. With 10.0.90, the current release, it is gone:
the user on the phone, same day, "Wow that fully fixes the issue."

## What was tried (2026-10-13, on the phone, Release builds)

| Build | Result |
|---|---|
| MAUI 10.0.20, as it is | Stops |
| MAUI 10.0.20, no preview images (every card shows its letter) | Still stops, "badly": decoding the previews is not the cause |
| MAUI 10.0.90, previews on | Gone |

- Scripted swipes (`adb shell input swipe`) did not show it: recorded as a video, the list glides on for about
  two-thirds of a second and slows down smoothly, and the same swipe ends at the same place each time. It needs a real
  finger.
- No report on the internet matches it exactly. Closest: [dotnet/maui#33812](https://github.com/dotnet/maui/issues/33812)
  ("scrolling is still jittery on Android in .NET10", filed against 10.0.30, open, no cause found). Which change
  between 10.0.20 and 10.0.90 fixed ours is not known.
- [dotnet/maui#35344](https://github.com/dotnet/maui/issues/35344) is a different bug to know about: a scrolling
  regression on Android that came in with 10.0.60 and is fixed in 10.0.90. So do not stop at a version in between.

## How

1. A branch of its own, from `develop` once the mobile UI redesign is merged (or from that branch, the user's call).
2. Change `Version="10.0.20"` to `Version="10.0.90"` in the eight project files that reference MAUI:
   - `Microsoft.Maui.Controls`: `DesktopApp/AzurLaneModManager.DesktopApp`, `MobileApp/AzurLaneModManager.MobileApp`,
     `MobileApp/AzurLaneModManager.MobileApp.Prototyping`, `Shared/AzurLaneModManager.Ui`,
     `Shared/AzurLaneModManager.Ui.Animations`, `Shared/AzurLaneModManager.Progress.Ui`.
   - `Microsoft.Maui.Essentials`: `MobileApp/AzurLaneModManager.MobileApp.ApiIntegration`,
     `MobileApp/AzurLaneModManager.MobileApp.ShizukuAccess`.
3. Build both apps; the mobile app built with 10.0.90 without a warning on 2026-10-13. The installed workload
   (`maui-windows` 10.0.20) was not changed for that; whether the desktop app needs a newer one has to be seen.
4. Go through every screen of both apps, on MuMu and on the phone, in portrait and landscape and in both themes: an
   update of the UI framework can change any of them.
5. `Scripts/validate-commit.ps1` as for every commit.

## Differences already seen with 10.0.90 (phone, portrait)

- **The library's cards** have more space to the sides of the list and between the cards. The 10.0.80 notes list a fix
  for the grid's spacing in the first row and column, which fits. The list's margin and spacing may need a new look.
- **The details page's back button** shows as a round dark button; check it against how it looks now.
- The home page, the settings, the Shizuku form, the filter popup (size, dimming) and the details page otherwise
  looked right. Not looked at: landscape, the dark theme, MuMu, the desktop app.

## Open

- Whether the cutout handling (`SafeAreaEdges`, see [library-header-height.md](library-header-height.md)) behaves the
  same in landscape with 10.0.90.
