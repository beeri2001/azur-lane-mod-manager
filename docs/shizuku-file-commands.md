# Shizuku file-access commands (EN/Global client)

Pre-check for the Shizuku file-access layer. Every command below was run by hand with
`adb shell` on two devices (the MuMu emulator and a Samsung phone) before any C# was written.
The read commands were later run through Shizuku itself in M4 (see "Verified through Shizuku"); the write commands
have not been (see "Not verified").

## Test environment

| Item | Emulator | Phone |
|---|---|---|
| Device | MuMu, `localhost:7555` (also `emulator-5558`) | Samsung SM-A566B, wireless debugging |
| Android | 12 (API 32), x86_64 | 16 (API 36), arm64-v8a |
| Users | single (`UserInfo{0:Owner}`) | single (`UserInfo{0}`) |
| Shell identity | `uid=2000(shell)`, groups incl. `1078(ext_data_rw)`, `1079(ext_obb_rw)` | same groups |
| SELinux context | `u:r:adbd:s0` | `u:r:shell:s0` (closer to what Shizuku's server uses) |
| Userland | toybox 0.8.4-android | toybox 0.8.12-android |
| Game | `com.YoStarEN.AzurLane` | `com.YoStarEN.AzurLane` |
| Shizuku | `moe.shizuku.privileged.api` installed | installed |

All of `ls stat find cat cp mv rm mkdir test wc cmp head dd sha256sum od` live in `/system/bin` on both.
`ext_data_rw` is what lets the shell user into other apps' `Android/data`.
The exact package capitalization `YoStarEN` was confirmed by `pm list packages` on both devices.

## Paths (EN/Global)

- Game data: `/storage/emulated/0/Android/data/com.YoStarEN.AzurLane/files/AssetBundles`
- `/sdcard`, `/mnt/sdcard`, `/storage/self/primary` all resolve to `/storage/emulated/0`. One root is enough.
- `<package>/AssetBundles` (without `files/`) does **not** exist on either device. No alt path needed.
- `live2d/char` does **not** exist on EN on either device. `live2d` is flat (no subdirectories).
- Entry counts (all regular files, no subdirectories):

  | Directory | Emulator | Phone |
  |---|---|---|
  | `painting` | 10250 | 5655 |
  | `live2d` | 259 | 262 |
  | `spinepainting` | 450 | 456 |
  | `shipyardicon` | 686 | 190 |
  | `AssetBundles` itself | 196 dirs + 9 files | 106 dirs + 9 files |
- Base OBB (`Android/obb/com.YoStarEN.AzurLane/main.93007...obb`, ~1.5 GB) is a separate location, not used for mods.
- Filenames in `painting`, `live2d`, `spinepainting` contained only `[A-Za-z0-9_.:-]`; one has a dot
  (`bulisituoer_3_rw-mesh.txt`). Still pass paths as argv entries, never spliced into a shell string.

## Read commands (implement now)

Run each as an argv array through Shizuku's `newProcess`, not through `sh -c`.
The examples show the equivalent shell form.

| Purpose | Command | Notes |
|---|---|---|
| Exists | `test -e P` | exit 0 = yes, 1 = no. No output. |
| Is directory | `test -d P` | exit 0 = directory, 1 = otherwise. |
| List a directory (one call) | `find D -maxdepth 1 -mindepth 1 \( -type d -printf 'd|%s|%f\n' \) -o \( -type f -printf 'f|%s|%f\n' \)` | One line per entry: `d|size|name` or `f|size|name`. 10250 entries in ~136 ms end to end (adb round-trip baseline ~63 ms). As argv, the parentheses are plain arguments (no backslashes). |
| Stat one path | `stat -c '%F\|%s\|%Y\|%n' P` | `regular file` or `directory`, size, mtime (epoch), path. |
| Read whole file | `cat P` | Streamed on stdout. Byte count equals `stat` size; SHA-256 of the pulled bytes matched the device (via `adb exec-out`). |
| Ranged read | `dd if=P bs=N skip=K count=M` | Verified: `bs=1024 skip=1 count=1` returned 1024 bytes. `head -c N P` for a prefix (first bytes were `UnityFS`). |

### `find -printf` support in this toybox

- The supported set is **identical on toybox 0.8.4 (Android 12) and 0.8.12 (Android 16)**.
- Works: `%s` size, `%f` name, `%p` path, `%T@` mtime (epoch with fraction), `%m` mode, `%u` owner, `%i` inode.
- Does **not** work: `%y` (type), `%h`, `%d`, `%t`, `%Ts`, `%A`, `%C`. `%P` prints empty.
  Type therefore comes from `-type d` / `-type f` branches with a literal prefix, as above.
- `%f` on the start path itself prints the whole path; only entries found during traversal give bare names.
- The typed listing's line count matched a plain `find | wc -l` on both devices (205 on the emulator, 115 on the phone).
- Fallback if `-printf` ever fails: **`ls -l D`** (parse columns; the name is everything after the 8th field).
  Prefer it over `find -exec stat -c '%F|%s|%n' {} +`, which was fast on the emulator but ~5x slower than `ls -l` on the phone (see below).

### Timings on `painting`, adb round-trip included

Each run's line count confirmed it produced the full listing.

| Command | Emulator (10250 files) | Phone (5655 files) |
|---|---|---|
| `find` typed `-printf` | 136 ms | 280 ms |
| `ls -l` | 274 ms | 326 ms |
| `find -exec stat -c` | 186 ms | 1368 ms |
| baseline (`echo`) | 63 ms | 204 ms |

The phone's baseline is high because it is connected over wireless adb. Over baseline, the typed `find` costs about
76 ms for 5655 entries on the phone. Take-away: one typed `find` per directory is fast on both.

(An earlier version of the emulator numbers was invalid: one run used an unsupported specifier and one had an unquoted `|`.
They were re-measured.)

## Error behavior (read side)

Exit codes are not informative: everything is `1`. Classify by stderr text.

| Situation | Exit | stderr / stdout |
|---|---|---|
| `find` on missing path | 1 | `find: '<path>': No such file or directory` |
| `find` on a path we may not enter (`/data/data/<pkg>`) | 1 | `find: '<path>': Permission denied`. The emulator also printed the root name on stdout first; the phone did not. |
| `cat` on missing file | 1 | `cat: <path>: No such file or directory` |
| `test -e/-d` false | 1 | none |

Treat any non-zero exit as failure and ignore stdout when it is non-zero.

## Write / delete / mkdir commands (declare now, implement later)

Tested **only** in a scratch folder inside this manager app's own external directory
(`Android/data/com.beeri2001.azurlanemodmanager.mobileapp/files/alm_probe`), never in the game's directory.
Everything created was removed, including the parent directories the test had to create.
Both devices behaved the same except where noted. On the phone the manager app is not installed, and the shell user
could still create directories under `Android/data/<package>` on Android 16.

| Purpose | Command | Result |
|---|---|---|
| Create directory | `mkdir -p P` | exit 0; creates missing parents; works with a space in the name. Created directories are owned `shell:ext_data_rw`, mode `drwxrws---`. |
| Write (stdin to file) | `sh -c 'cat > "$1"' sh P` with the data on stdin | Path passed as a positional argument, so it never appears in the command string. Worked with a space in the path. |
| Atomic replace | write `P.tmp`, then `mv -f P.tmp P` | exit 0, content replaced. |
| Delete file | `rm P` | exit 0; missing file: exit 1 + `No such file or directory`. |
| Delete file, ignore missing | `rm -f P` | exit 0 even when missing. |
| Delete empty directory | `rmdir D` | non-empty: exit 1 + `Directory not empty`. |
| Delete directory tree | `rm -r D` | exit 0. |

Binary safety: 8192 random bytes (including `0x0A` and `0x0D`) written through stdin and read back matched byte for byte.

Surprises to remember:
- `mkdir D` on an **existing** directory (no `-p`) is inconsistent: the emulator (toybox 0.8.4) returned exit 0 with no error,
  the phone (0.8.12) returned exit 1 with `File exists`. Do not rely on either; check with `test -d` first.
- A first binary test appeared to fail: a 4096-byte input arrived as 95 bytes. Cause: `adb.exe` on Windows treats byte `0x1A`
  (Ctrl-Z) on stdin as end-of-file; the first `0x1A` in that data was at offset 95. This is a test-harness artifact
  (Windows `adb.exe`), not a device or `cat` problem. It should not apply to Shizuku's file-descriptor pipes, but that is unverified for stdin (see "Not verified").

## Verified through Shizuku (M4, 2026-09-20)

The app ran the read commands through Shizuku's `NewProcess` as argv arrays (no shell) on both devices. On the emulator
Shizuku's server runs as root; on the phone it runs as `shell`.

- **Listing and exists.** `test -d` and the typed `find` (with the parentheses as bare argv entries) worked on both devices.
  The app's entry counts equal adb's counts taken at the same time, and its summed sizes equal adb's on the emulator:
  emulator 259 / 10250 / 450 / 686, phone 262 / 5696 / 456 / 190 (`live2d` / `painting` / `spinepainting` / `shipyardicon`).
  The phone's `painting` count is higher than the 5655 in the table above because the game downloaded more files since the pre-check.
  Timings from the app: `test` 27-67 ms, `find` 8-88 ms per directory, 10250 entries in about 190 ms.
- **Reading contents (`cat` over Shizuku's pipe).** One bundle per directory was streamed completely (0.03 - 11 MB) on each device.
  The SHA-256 of every file equals `sha256sum` on the device and the byte count equals the listed size, so binary data
  arrives intact through `IRemoteProcess`'s stdout pipe.

## Not verified (must be checked at the matching milestone)

1. **Other Android versions / toybox builds.** Android 12 (toybox 0.8.4) and Android 16 (0.8.12) agree on everything that
   matters here. Versions in between and older were not tested; keep the `ls -l` fallback.
2. **Can the game read files the shell user wrote?** Files created by shell are owned `shell:ext_data_rw`, mode 660,
   while the game runs as its own app user. Whether the game can read them was not tested, because that requires writing into the
   game's own directory. Test with one harmless new file in M5, with approval, before any real write feature.
   (Shizuku on the emulator runs as root, so files it creates may have different ownership than on the phone.)
3. **Write and delete through Shizuku.** All write/delete/mkdir commands above ran as `adb shell`. The stdin half of the
   pipe transport (`IRemoteProcess.getOutputStream`) with large binary data has not been used yet, including whether a
   `0x1A` byte survives it (the Windows `adb.exe` artifact above should not apply).
4. **Error paths in the app.** Not exercised yet: Shizuku dying or its permission being revoked while a scan or read runs,
   a missing file or directory reported through the reader's exceptions, and the app's UI while it happens.
