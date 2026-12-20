# Shizuku file-access commands (EN/Global client)

Pre-check for the Shizuku file-access layer. Every command below was run by hand with
`adb shell` on two devices (the MuMu emulator and a Samsung phone) before any C# was written.
The read and write commands were later run through Shizuku itself, in M4 and M5 (see "Verified through Shizuku"),
including against real game data and a real mod (see "Verified against real game data").

## Test environment

| Item | Emulator | Phone |
|---|---|---|
| Device | MuMu, `localhost:7555` (also `emulator-5558`) | Samsung SM-A566B, wireless debugging |
| Android | 12L (API 32), x86_64 | 16 (API 36), arm64-v8a |
| Users | single (`UserInfo{0:Owner}`) | single (`UserInfo{0}`) |
| Shell identity | `uid=2000(shell)`, groups incl. `1078(ext_data_rw)`, `1079(ext_obb_rw)` | same groups |
| SELinux context | `u:r:adbd:s0` | `u:r:shell:s0` (closer to what Shizuku's server uses) |
| Userland | toybox 0.8.4-android | toybox 0.8.12-android |
| Game | `com.YoStarEN.AzurLane` | `com.YoStarEN.AzurLane` |
| Shizuku | `moe.shizuku.privileged.api` installed | installed |

All of `ls stat find cat cp mv rm mkdir test wc cmp head dd sha256sum od` live in `/system/bin` on both.
`ext_data_rw` is what lets the shell user into other apps' `Android/data`.
The exact package capitalisation `YoStarEN` was confirmed by `pm list packages` on both devices.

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

## Error behaviour (read side)

Exit codes are not informative: everything is `1`. Classify by stderr text.

| Situation | Exit | stderr / stdout |
|---|---|---|
| `find` on missing path | 1 | `find: '<path>': No such file or directory` |
| `find` on a path we may not enter (`/data/data/<pkg>`) | 1 | `find: '<path>': Permission denied`. The emulator also printed the root name on stdout first; the phone did not. |
| `cat` on missing file | 1 | `cat: <path>: No such file or directory` |
| `test -e/-d` false | 1 | none |

Treat any non-zero exit as failure and ignore stdout when it is non-zero.

## Write / delete / mkdir commands (implemented in M5)

The pre-check by hand was done **only** in a scratch directory inside this manager app's own external directory
(`Android/data/com.beeri2001.azurlanemodmanager.mobileapp/files/alm_probe`), never in the game's directory.
Everything created was removed, including the parent directories the test had to create.
(The M5 check through Shizuku, below, ran in a scratch directory inside the game's files directory.)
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
  (Ctrl-Z) on stdin as end-of-file; the first `0x1A` in that data was at offset 95. This is a test-harness artefact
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

## Verified through Shizuku (M5, 2026-09-20)

The debug code named in this and the next section (the debug page's buttons and `FileWriteDebugService`) was removed
with the Prototyping project on 2026-10-13; the results stand.

The app's "Debug: run write check" button (`FileWriteDebugService`) ran the writer against a scratch directory
`<game files>/alm_probe` on both devices (emulator: Shizuku as root, phone: Shizuku as `shell`). All 11 steps passed on both,
and afterwards no `alm_probe` was left in the game's files directory.

- **Create directory** with `mkdir -p`, including creating the same directory twice (the plain `mkdir` difference between the devices is avoided).
- **Write over Shizuku's stdin pipe:** a 2 MB pseudo-random file (fixed seed, so it contains `0x0A`, `0x0D` and `0x1A`) was written with
  `sh -c 'cat > "$1"' sh P.alm-part` and moved into place with `mv -f`, then read back through the reader: SHA-256 equal, listed size equal, and
  only one entry in the directory (no temporary file left). This also covers the `0x1A` question in the surprises above: it does not
  affect Shizuku's pipes. Times: 79 ms (emulator) and 315 ms (phone) for 2 MB.
- **Replace** an existing file with different, smaller content (300 KB): verified the same way.
- **Refused as expected:** write into a missing directory (`AzurLaneFileNotFoundException`), write over a directory
  (`AzurLaneFileOperationFailedException`, checked before `mv` could move the temporary file into it), `rmdir` of a non-empty directory
  (`AzurLaneFileOperationFailedException`), deleting the game's files directory (`AzurLaneFilePathNotAllowedException` from the path guard,
  before any command runs), deleting a missing file (`AzurLaneFileNotFoundException`).
- **Delete** a file (`rm`) and an empty directory (`rmdir`).

## Verified through Shizuku (M5 extra checks, both devices, 2026-09-20 and 2026-09-22)

The app's "Debug: run extra checks" button (`FileWriteDebugService.RunExtraChecksAsync`) ran on the MuMu emulator (Shizuku as root,
2026-09-20) and on the phone (Shizuku as `shell`, 2026-09-22), both times in the same `alm_probe` scratch directory. All steps passed
on both devices, and the scratch directory was removed at the end every time.

- **Source fails halfway.** Overwriting a 1 MB file with a source that throws after 512 KB is refused (`AzurLaneFileOperationFailedException`),
  the original file is byte-identical afterwards, and no `.alm-part` file is left. (The command sees end-of-file when the input stream closes and
  exits 0, so this relies on the runner rethrowing the source's error before `mv` runs.)
- **Cancelled write.** Cancelling after 300 ms while data is still arriving throws `OperationCanceledException`; the original file is unchanged and
  no temporary file is left.
- **Recursive delete.** `rm -r` on a tree (`tree/a/b/file.bin`) works, and the check's final cleanup (`rm -r` of the whole scratch directory, with files
  and subdirectories in it) works.
- **Shizuku stopped during use.** `kill` of the Shizuku server while the check was running: the app did not crash, the remaining steps failed with
  `AzurLaneFileAccessUnavailableException` ("Shizuku is not ready (state: NotRunning)"), the screen changed to "Shizuku is not running" with an
  "Open Shizuku" button, and the scratch directory stayed behind (its cleanup failed with the same exception, as expected). After starting Shizuku again
  from its own screen the same app process went back to Ready, rescanned by itself, and the next run removed the leftover directory with `rm -r`.
- **Ownership of files Shizuku creates.** Owner `root` on the emulator (rooted Shizuku) or `shell` on the phone (adb-started Shizuku), group
  `ext_data_rw`, files mode `660`, directories `2770` (setgid), SELinux type `media_rw_data_file`. The game's own files are owned by the
  game's own app uid with the same modes, so only the owner differs — see "Verified against real game data" below for how this tells
  apart game-written and Shizuku-written files.

## Verified through Shizuku (Shizuku dying mid-command, 2026-09-22)

Every earlier "Shizuku stopped during use" test (above) killed the server *between* commands, where the app's own readiness check
(`ShizukuFileCommandExecutor.ExecuteAsync`, checking `ShizukuState.Ready` before starting) already stops it before anything runs. This
tests the harder case: Shizuku dying while a command is actually talking to it.

- **Found a real gap.** A debug tool read a large file slowly (10 ms delay per 64 KB chunk) so there was a wide window to kill
  `shizuku_server` mid-transfer. Doing so surfaced a raw, untranslated `Android.OS.DeadObjectException` instead of
  `AzurLaneFileAccessUnavailableException`. Cause: `RunAsync`/`RunWithInputAsync` (used by list/exists/write) run their entire lifecycle
  inside `ExecuteAsync`'s try/catch, so a mid-command death is always caught and translated; but `OpenReadAsync`'s returned stream
  (`ShizukuProcessStream`) does its `Read`/`ReadAsync` and exit-code check *after* that guard already returned, so nothing was
  translating exceptions from those calls. Killing the server appears to also break the spawned `cat` process, so the pipe hits an
  unexpected EOF; checking the exit code then makes a Binder call to an already-dead remote object, which is what throws
  `DeadObjectException`.
- **Fixed.** `ShizukuProcessStream` now takes a `Func<Exception, Exception>` translator (`ShizukuFileCommandExecutor.Translate`, the
  same logic `ExecuteAsync` uses, including refreshing `ShizukuService`'s state) and wraps its `Read`/`ReadAsync` and `WaitFor()` calls
  with it. Re-running the same kill now throws `AzurLaneFileAccessUnavailableException` wrapping the `DeadObjectException`, consistent
  with every other operation, verified on the emulator.
- **No new exception type was added.** `AzurLaneFileAccessUnavailableException` already means "Shizuku is not usable right now, for
  any reason" — the app's UI already reacts to the state refresh this exception triggers, regardless of which code path threw it, so a
  separate type for "died mid-operation" specifically wasn't needed.

## Verified against real game data (M5, 2026-09-22)

Everything above used a scratch directory (`alm_probe`) the app created itself. This section is the first test against the
game's own real `AssetBundles` files, using a real mod from the user's mod library, on both the emulator and the phone.

- **The game reads files our writer wrote.** A real mod bundle (`live2d/tiancheng_cv_2`, Amagi(CV)'s Live2D skin) was
  written from the user's mod library over the game's own genuine bundle through `ShizukuAzurLaneFileWriter`. Azur Lane
  was opened and the modded skin rendered correctly, on both the emulator and the phone. This settles the "can the game
  read files Shizuku wrote" question below: yes.
- **Deleting a real bundle triggers the game's own repair.** Deleting `tiancheng_cv_2` through the writer and opening the
  game produced an in-game download popup (15.8 MB) and the game redownloaded its own genuine copy of the bundle by
  itself; no crash, no missing-asset error. The redownloaded file was byte-identical on both devices and matched the
  phone's own untouched original exactly, so this is the one true current server bundle, not a restore of whatever was
  on disk before. See the `game-auto-repair-behavior` note in the project's Claude memory for the full detail.
- **File ownership tells apart game-written and Shizuku-written files.** The game's own files (including the bundle it
  redownloaded) are owned by the game's own app user (`u0_a50` on the emulator, `u0_a428` on the phone); everything
  Shizuku itself writes is owned by whatever Shizuku runs as (`root` on the rooted emulator, `shell` on the phone),
  never the game's uid. A candidate signal for a future "is this bundle modded" check without hashing.

## Concurrency, and delete/mkdir idempotency (2026-09-23)

`WriteAsync` is not safe to call twice concurrently for the *same* path: the two calls would race for the same
temporary file. The writer now refuses a second concurrent write to a path already being written, with a new
`AzurLaneFileWriteInProgressException`, rather than letting them corrupt each other. Concurrent writes to
*different* paths, and any number of concurrent reads (same file or different files), are safe and were verified
on both devices with real, multi-`Task` concurrency (see the project's `concurrency-test-todo` Claude memory).

`DeleteAsync` and `CreateDirectoryAsync` do **not** need the same kind of guard, and were deliberately left
without one, because unlike a write they are idempotent: there is no "which content wins" ambiguity, only "is the
end state reached". `CreateDirectoryAsync` already used `mkdir -p`, which was already idempotent for "directory
already exists". `DeleteAsync` was changed to also be idempotent for "already gone": it now checks existence
first and returns instead of failing, and separately catches a not-found failure from the delete command itself
(for the case where something else deletes the path in the small window between that check and the command). A
non-empty directory with `recursive: false` is still refused; that is a real conflict, not an already-reached end
state. Verified with 5 repeated runs of a real write raced against a real delete of the same path on the emulator:
the delete never failed, and the final state was always either "gone" or exactly the new write's content, never
anything else — confirming there is no corruption, only an unsurprising "last action wins" outcome under a race.

## Not verified (must be checked at the matching milestone)

1. **A permission revoked while the app is running.** Shizuku kills the app when its permission is revoked, so this only matters at the
   next launch, and has not been specifically re-tested since M3.

Older Android versions than the two tested here are no longer in scope: `minSdkVersion` was raised to 32 (Android 12L, the older of
the two tested devices; the MuMu emulator reports itself as Android 12, but is API 32) on 2026-09-23, at the user's request, specifically so nothing untested is supported. Android 12
(toybox 0.8.4) and Android 16 (toybox 0.8.12) agree on everything that matters in this document; the `ls -l` listing fallback is
kept regardless, since it costs nothing to keep.
