# Azur Lane's own hash manifest files (hashes*.csv)

- **Status:** Researched (2026-10-16, MuMu): MD5, one list per download group, they cover exactly what the game has;
  not used by the apps yet
- **Origin:** user, 2026-09-27 ("there are hashes_xxx.csv files in there, no idea what they are for"), while testing real
  mod installs on MuMu
- **Related:** [mod-detection-via-file-ownership.md](mod-detection-via-file-ownership.md),
  [find-mods-already-in-the-game.md](find-mods-already-in-the-game.md), [game-auto-repair-behavior.md]
  (memory), [assetbundles-directory-survey.md](assetbundles-directory-survey.md)

## What was found

Directly in Azur Lane's `files` directory (not under `AssetBundles`), there are `hashes.csv` (the main one, ~1.9 MB) and
several category-specific ones: `hashes-cv.csv`, `hashes-dorm.csv`, `hashes-live2d.csv`, `hashes-manga.csv`, `hashes-map.csv`,
`hashes-painting.csv`, `hashes-pic.csv`. All were dated at the time of the last game launch. Each line is
`<bundle path relative to AssetBundles>,<size in bytes>,<32-hex-character hash>` (looks like MD5), for example:

```
live2d/tiancheng_cv_2,16543613,da1a3ef2d70d4d36bdf1615a907cdaac
loadingbg/login_260924,1633009,a74227c1894d58c16dd9d9ce4738026c
```

Confirmed the size and (presumably) hash for `tiancheng_cv_2` match the genuine file exactly (16,543,613 bytes). This is the
game's own record of what its assets should be - almost certainly what its patch/update process uses to decide what to
download, and possibly the source of the "auto-repair" behaviour already observed (a missing file gets redownloaded).

## Why this matters

- **A much stronger "is this mod applied" signal than file ownership.** Comparing a file's actual hash against this
  manifest's recorded genuine hash tells whether it is modded (or otherwise not what the game expects), without needing to
  delete it and see what comes back, and without depending on which uid wrote it (see
  [mod-detection-via-file-ownership.md](mod-detection-via-file-ownership.md), which used ownership instead).
- **Confirms real genuine hashes for reference**, which is useful for tests and for cross-checking imported mod data
  against what a "vanilla" file looks like.
- **Empirically, the game does NOT appear to re-validate against this manifest on every launch** for a file that already
  exists (our modded `tiancheng_cv_2`, a different size from its manifest entry, survived an app close/reopen unchanged and
  still rendered as the mod in-game) - so this is most likely only consulted during the update/patch process, not as a
  continuous integrity check. Not confirmed either way, just an observation from this one test.

## Researched (2026-10-16, MuMu, game version 9.3.384)

Compared with the listing of every file in `AssetBundles` made the same day (see
[assetbundles-directory-survey.md](assetbundles-directory-survey.md)), read-only:

- **The hash is MD5:** `loadingbg/bg_5`'s MD5, computed on MuMu, equals its entry (`b96de5b1c8dd4a2b6519a32d11da9933`).
- **One list per download group, no overlap:** 57,746 entries in all, no path in two lists. `hashes-painting.csv` has
  `painting` (10,240), `hashes-live2d.csv` `live2d` (260), `hashes-cv.csv` the voices in `cue` (2,792),
  `hashes-dorm.csv` `dorm3d` (5,948), `hashes-map.csv` `island` (7,747), `hashes-manga.csv` `mangapic` (392),
  `hashes-pic.csv` `gallerypic` (156); `hashes.csv` has everything else (30,211), including the rest of `cue` and
  `paintingface`, `char`, `shipmodels`, the icons, `spinepainting` and `loadingbg`. The groups are the ones `splitpack`
  names.
- **Each list has a version file:** `version.txt` 9.3.384 (the game), `version-painting.txt` 0.0.662,
  `version-live2d.txt` 0.0.967, `version-cv.txt` 0.0.844, `version-dorm.txt` 0.0.301, `version-map.txt` 0.0.96,
  `version-manga.txt` 0.0.144, `version-pic.txt` 0.0.41, and `version-s.txt` 71.
- **The lists name what the game has, nearly file for file:** only 34 listed files were not on disk (28 in `island`,
  3 in `cue`, 2 in `dorm3d`, 1 in `map`); the skin directories match exactly (`squareicon` 222 listed and 222 on disk,
  `herohrzicon` 180 and 180, `char` 3,262 and 3,262, ...).
- **They show which files are not the game's own:** 3,047 files had another size than their entry (2,463 in
  `painting`, 486 in `paintingface`, 92 in `shipyardicon`, 6 in `live2d`), and 489 files in `shipyardicon` were in no
  list. All of them were written on 2026-09-15 or 09-16, in one go, while the game's own files carry other dates (most
  of them 2026-09-13 and 2025-08-23): most likely a mod pack copied onto MuMu then. The size alone found them; the MD5
  would also find a replaced file of the same size.
- **Ownership would have missed them:** a mismatched `painting/leiniya_2_n` is owned by the game's own user (10050),
  and an unlisted `shipyardicon/xianghe_h` by another app's user (10047, probably the file manager that copied it). So a
  file copied by other means can carry the game's owner, which weakens
  [mod-detection-via-file-ownership.md](mod-detection-via-file-ownership.md).

## What it could be used for

- **The check of the installed mods** could compare a file with the game's own entry as well as with the mod's: a file
  that matches the list is the game's again (repaired or updated), so the mod is "no longer applied" for certain.
- **A scan for files that are not the game's own**, also those written by other tools, by size first and MD5 where the
  size matches; with the lists read through Shizuku, like the game's files.
- **Reference hashes** of the original files, for tests and for checking imported mods.

## Not decided / not done

- Whether and how the apps use the lists (above).
- When the game rewrites them: at launch, after an update, or after it downloads a group; and whether it re-checks
  existing files against them (one earlier observation says it does not, at least not at launch).
