# The desktop app's screens lag when they open

- **Status:** To do
- **Origin:** user, 2026-10-20, while testing the export on their PC (a Debug build)
- **Related:** [../desktop-app.md](../desktop-app.md)

## What

The desktop app's screens take a noticeable moment to appear when they are opened. To look at later.

## Open

- Measure which screens lag and by how much, in a Release build too: the user's test was a Debug build, which is
  slower to build its pages.
- Find where the time goes: building the page's XAML, loading data or images when it appears, or the first layout of a
  long list (the library's cards).
