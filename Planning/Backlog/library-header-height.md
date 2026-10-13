# The mod library's header and filters take too much height

- **Status:** Done (2026-10-13)
- **Origin:** user, 2026-10-13 ("the header & filters in the mod-library screen are too large", "vertically")
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md), [mod-card-size-setting.md](mod-card-size-setting.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

Above the cards the library page (`ModListPage`) had the navigation bar, the search box, the row with the three filter
buttons (State, Type, Subtype) and the line with the number of mods. Together they were too tall. It showed most with
the phone held sideways: there they took more than half of the screen's height, so barely one row of cards was visible.

## Done (2026-10-13)

- **Less tall controls:** the search box is 40 high (set, because Android gives a text field a taller height of its own);
  the filter buttons have less padding and are as tall as the search box when they share its row. Less space around
  both.
- **The count of mods** ("38 mods", "3 of 38 mods") stands inside the search box, at its right end. Its own line is
  gone.
- **Landscape:** the search box and the three filters lie in one row; the filters together get 1.5 times the search
  box's width. In portrait the filters stay under the search box. `ModListPage` places the two in one grid from its
  size, like the home page does with its panels.
- **The State filter** no longer lists "Installing" and "Uninstalling" (user: they last only a moment).
- **The filter popup** found on the phone held sideways:
  - Its options could not all be reached: the list had a fixed greatest height, taller than the page there. The title
    is now in an `Auto` row and the options in a `*` row of a grid, so the options get the height that is left and
    scroll; the card is as tall as its options when they fit.
  - Its dimming left the strip beside the camera cutout white. See "The cutout strip" below.
- Checked on MuMu (landscape) and on the phone (portrait and landscape): the header, the popup's height and scrolling,
  the dimming, and that the home page, the settings, the Shizuku form, the details page and the progress window look
  as before.

## The navigation bar (2026-10-13, its own commit)

The bar with the page's title and the back button was a lot of dead space with the display in landscape mode (user). It is
the same bar on every page, so every page gets the change.

- In landscape the bar is 40 high, as tall as the search box; in portrait it has the height Android's theme gives it
  (56 on the phone). The status bar strip above it, with the clock, is the system's and stays.
- `App` sets the height on Android's own bar whenever the navigation page's size changes, so it follows the phone
  being turned while the app is open.
- Why not MAUI's setting for it (the Android-specific `NavigationPage.BarHeight`): in MAUI 10.0.20 it is only read
  when the bar is built. Set at startup it worked; changed later it did nothing. MAUI's source confirms it: the bar is
  built once with a fixed height, and nothing on the Android side applies a changed value.
- Two things that did not work on the way: `Window.SizeChanged` with only the setting (right at startup, never
  updated), and `DeviceDisplay.MainDisplayInfoChanged`, which follows the phone's motion sensor and so does not fire
  for a rotation made through adb.
- Checked on the phone: turned to landscape and back twice with the app open, on the home page and in the library.
  On MuMu: starts in landscape with the less tall bar.

## The cutout strip

In .NET 10 every layout (`Grid`, a stack) keeps clear of the camera cutout and the system bars by itself
(`SafeAreaEdges`, default `Container`); a page fills the screen (`None`); a `ScrollView` does nothing on Android unless
told to. See [Safe area layout](https://learn.microsoft.com/en-us/dotnet/maui/user-interface/safe-area?view=net-maui-10.0).

The page template that lays the progress window over every page (`PageWithProgressWindow`) has a grid as its root, and
that grid kept every page's whole content out of the strip. So nothing a page did could reach it, which is why
`SafeAreaEdges="None"` on the details page had no effect earlier. Now:

- The template's grid is `SafeAreaEdges="None"`; each page keeps its own content clear.
- A page whose root is a layout needs nothing: the layout does it. A page whose root is a `ScrollView` (`MainPage`,
  `SettingsPage`, `ShizukuPage`) sets `SafeAreaEdges="Container"` on the page. Set on the `ScrollView` instead, the
  home page's game button slid under the system buttons.
- What must reach the screen's edges sets `SafeAreaEdges="None"` on its own layout: on `ModListPage` the page's grid
  and the popup's backdrop.

## Not done

- **The title bar is not dimmed** while the popup is open: it belongs to the navigation, above the page. Showing the
  popup as a see-through page of its own over everything would cover it; started and dropped once the simpler fix
  worked.
- **The details page's image** could now run under the cutout strip, in place of the dark fill used there.
- Letting the header scroll away with the cards.
