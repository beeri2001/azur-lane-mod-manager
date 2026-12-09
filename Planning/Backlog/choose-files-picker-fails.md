# "Choose files" fails before the import starts

- **Status:** Open (bug, 2026-12-09)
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

Not known yet.
The location is the only difference found between the failed and the working try; it was not tried again in the hidden
directory, nor with fewer files there.

## Open

- Reproduce it: the same files under `%LocalAppData%\Temp`, once with one file and once with all of them, and in another
  hidden directory, to see whether the hidden directory, the Temp directory or the number of files is the cause.
- Depending on the cause, either work around it (for example the Win32 file dialog instead of the WinRT picker), or
  show a failure that says what to do, such as moving the files or dragging them onto the app.
