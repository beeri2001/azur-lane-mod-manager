# The filter buttons show the letter "v" instead of a chevron

- **Status:** Done (2026-12-20): the buttons show the icon font's chevron, in both apps
- **Origin:** user, 2026-12-19

## What

The filter buttons of both apps' libraries (State, Type, Subtype) end in a plain letter "v" that stands for a downward
chevron. It should be the real icon.

## How

`FilterButtonView`, in the shared `Ui` project, has a label with the text "v". The icon font already has the chevron:
`AppIcons.ChevronDown`, with `AppIcons.FontFamily`. Changing that one label changes both apps. Check the icon's size and
its place next to the text in both.

Done as described, at size 16. Looked at on MuMu and in the desktop app.
