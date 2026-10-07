# Azur Lane's own hash manifest files (hashes*.csv)

- **Status:** Found, not yet used for anything
- **Origin:** user, 2026-09-27 ("there are hashes_xxx.csv files in there, no idea what they are for"), while testing real
  mod installs on MuMu
- **Related:** [mod-detection-via-file-ownership.md](mod-detection-via-file-ownership.md), [game-auto-repair-behavior.md]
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

## Not decided / not done

- Which hash algorithm exactly (assumed MD5 from the 32-hex-character length; not verified against a computed MD5).
- Whether the main `hashes.csv` and the category-specific ones overlap or complement each other (found the same
  `tiancheng_cv_2` name meaning different things in `hashes.csv` under `char/`, `paintingface/` and `shipmodels/`, versus
  the live2d bundle itself only in `hashes-live2d.csv` - so the split is not simply "by asset type" in an obvious way).
- Whether these files are refreshed only at launch, only after an update, or on some other schedule, and whether the app
  could read them (through the same reader used for `AssetBundles`, since they are outside `AssetBundles` but inside the
  game's own `files` root) to get genuine reference hashes without needing `AssetBundles/` at all.
