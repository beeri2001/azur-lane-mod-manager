# "Choose files" fails before the import starts

- **Status:** Done (2026-12-09): Windows' older pickers failed on anything under the Temp directory; the app now uses the
  Windows App SDK's pickers
- **Origin:** user, 2026-12-09, while trying the faction loading screens on MuMu
- **Related:** [../importer.md](../importer.md)

## What

In the desktop app's import, the user clicked **Choose files**, went to a directory with nine bundles, selected them all
with Ctrl+A and pressed Enter.
Windows' file picker failed before the app got any files, so the import never started, and the app showed its failure.

The log has:

```
Choose files to import failed:
System.Runtime.InteropServices.COMException (0x80004005): Unspecified error (0x80004005)
   at AzurLaneModManager.DesktopApp.Services.PathPicker.ChooseFilesAsync()
   at AzurLaneModManager.DesktopApp.ViewModels.Import.ImportViewModel.ImportChosenFilesAsync()
```

It is thrown by `FileOpenPicker.PickMultipleFilesAsync` in `PathPicker.ChooseFilesAsync`.

The bundles were in a directory under `%LocalAppData%\Temp`, which is hidden.
The same nine bundles, copied to a normal directory on another drive, were imported through **Choose files** without a
failure.
The app did not run as administrator.

## Cause

The Temp directory.
The same nine bundles were chosen in five directories, each once as one file and once all nine:

| Directory | Result |
|---|---|
| Under `%LocalAppData%\Temp`, with a long path | Failed |
| Under `%LocalAppData%\Temp`, with a short path | Failed |
| A hidden directory on another drive | Worked |
| A long path on another drive, not hidden | Worked |
| Under `%LocalAppData%`, not in Temp | Worked |

The number of files, the hidden attribute and the path's length made no difference.
**Choose directory** failed the same way on a directory under Temp.
The pickers of `Windows.Storage.Pickers` hand back a `StorageFile` or `StorageFolder`, and that fails for anything under
Temp.

## Done

- `PathPicker` now uses the Windows App SDK's pickers (`Microsoft.Windows.Storage.Pickers`), which return paths, for
  files, directories and the preview image.
- Tried in the app: **Choose files** with one file and with all nine, in both Temp directories, **Choose directory**
  under Temp, a hidden directory on another drive, and the preview image on a mod's details page; none failed.
