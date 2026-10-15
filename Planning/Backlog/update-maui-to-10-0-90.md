# Update MAUI from 10.0.20 (the mod library's scrolling stops by itself)

- **Status:** Done (2026-10-15): updated to 10.0.110, the newest stable release then, not 10.0.90 as first planned
- **Origin:** user, 2026-10-13 ("Scrolling through the mod-library seems odd, it constantly stops at random, a bit after I've already stopped touching the screen")
- **Related:** [library-header-height.md](library-header-height.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [staggered-card-loading.md](staggered-card-loading.md), [preload-preview-images.md](preload-preview-images.md)

## Why

On the phone the mod library's list stopped by itself: the user swipes, lets go, and a moment later the list stands
still where it should have glided on. It happened constantly and at no fixed place.

It is a bug in MAUI 10.0.20, the version every project was built with. With 10.0.90 it was gone: the user on the
phone, 2026-10-13, "Wow that fully fixes the issue."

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

## Done (2026-10-15)

**Version 10.0.110** in the six project files that reference MAUI: `Microsoft.Maui.Controls` in
`DesktopApp/AzurLaneModManager.DesktopApp`, `MobileApp/AzurLaneModManager.MobileApp`, `Shared/AzurLaneModManager.Ui`,
`Shared/AzurLaneModManager.Ui.Animations` and `Shared/AzurLaneModManager.Progress.Ui`, and `Microsoft.Maui.Essentials`
in `MobileApp/AzurLaneModManager.MobileApp.ShizukuAccess`.

**Why 10.0.110 and not 10.0.90:** three releases came after 10.0.90 (10.0.100, 10.0.101, 10.0.110, the last of
2026-09-22). Their release notes list nothing that touches this app: the known problems after 10.0.90 are in parts it
does not use (`SwipeView`, `WebView`, Material 3, an SVG app icon), and `Page.OnBackButtonPressed`, which 10.0.100
stopped calling, is fixed again in 10.0.101 (the mod library uses it to close a filter's popup). 10.0.100 also fixes
several CollectionView problems on Android (items sized wrongly after a rotation, keeping the scroll position).

**Checked:**

- Both apps build without a warning (the installed `maui-windows` workload was not changed); all 327 tests pass.
- The phone (Release build, user, 2026-10-15): "everything seems to work correctly, and the scrolling is now fast &
  correct as well". It lags a little while previews load, which is [preload-preview-images.md](preload-preview-images.md).
- MuMu (Debug build, landscape): the home page, the library (card spacing and columns as before), the filter popup
  (the back button closes it), the details page (its back button is the plain arrow, as before), the settings and the
  Shizuku form; the home page, the library, the details page and the settings in the dark theme too. The back button goes from the
  details page to the library, to the home page and out of the app.
- With 10.0.90 (2026-10-13) the phone showed more space around the library's cards and a round dark back button on
  the details page; with 10.0.110 the user saw nothing wrong on the phone, and MuMu shows neither.

**A Debug build after the update crashes at start** until its old build output is gone:
`MissingMethodException: Method not found: int .Style.get_Maui_Material3_Theme_NoActionBar()`. MAUI 10.0.110 asks the
app's resources for a style that the Debug build, built on top of the 10.0.20 output, does not have; `dotnet clean`
does not remove all of it. Delete `MobileApp/AzurLaneModManager.MobileApp/bin/Debug` and `obj/Debug` once (also for a
build from Visual Studio). A Release build built fresh, and the validation script's fresh worktree, are not affected.

## Not checked

- Landscape on the phone, and with it the cutout handling (`SafeAreaEdges`, see
  [library-header-height.md](library-header-height.md)).
- The desktop app on screen: it builds, it was not started.
