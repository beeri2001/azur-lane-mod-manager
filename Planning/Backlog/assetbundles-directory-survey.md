# Survey Azur Lane's AssetBundles directories

- **Status:** Survey done (2026-10-16, on MuMu): what every directory holds, how the skin directories hang together;
  what becomes of it (reference data, more importer directories, new mod kinds) is not decided
- **Origin:** user, 2026-09-27, after finding `loadingbg` holds several dated login/loading variants that rotate rather
  than a single fixed file per slot ("go through all of the directories in Azur Lane's AssetBundles, see what they all
  contain, and see how they are structured")
- **Related:** [importer-real-world-problems.md](importer-real-world-problems.md) (the `loadingbg` finding that prompted
  this), the known game directories in `AzurLaneModManager/Shared/AzurLaneModManager.AzurLaneFiles/AzurLaneFileConstants.cs`
  (`BundleDirectories`) and `KnownGameDirectories.cs`, which the importer uses as its allow-list,
  [mod-detection-via-file-ownership.md](mod-detection-via-file-ownership.md), [game-hash-manifest-files.md](game-hash-manifest-files.md)

## What

Go through `AssetBundles/` directory by directory: what kind of files are in it, whether several files compete for one
visible "slot" the way the dated login screens do, whether file names follow a pattern that says what a file is (a ship
id, a date, an event tag), and roughly how big and how many files each directory holds.

## Why

- The importer's list of known game directories is short and hand-picked; a survey shows what other directories a mod
  could target.
- Mod kinds beyond skins and loading/login screens need to know which directories they touch before they can be
  modelled.
- Whether `loadingbg` is the only directory with a rotation matters for importing and for what "installed" means.

## How it was done (2026-10-16)

On MuMu (Android 12, the EN client, last updated 2026-09-26), read-only, through adb as root: every file under
`.../com.YoStarEN.AzurLane/files/AssetBundles` with its size and date (`find` and `stat`), then summarised on the PC.
About 27 files whose names contain spaces got no size; the counts below leave them out.

## Findings

**Size:** 118 top-level directories (6 files lie directly in `AssetBundles`), 6,506 directories in all, 58,241 files,
29.2 GB. The "roughly 200" of the first listing (2026-09-27) does not hold now.

**Not every skin has every file.** Of the 2,236 skins with a `paintingface` file, `painting` has 2,199, `char` 2,065
and `shipmodels` 2,060, but `shipyardicon` 652, `squareicon` 199, `herohrzicon` 180 and `qicon` 184. The game's own hash
lists (see [game-hash-manifest-files.md](game-hash-manifest-files.md)) name exactly these files: `squareicon` 222 listed
and 222 on disk, `herohrzicon` 180 and 180. So the icon directories are not partly downloaded: only some ships and
skins have these icons. The game does download in groups (`splitpack` names them: `group_cv`, `group_dorm`,
`group_gallery_pic`, `group_map`, `group_painting`, ...), but on MuMu only 34 listed files were missing (corrected
2026-10-16, after comparing with the hash lists; the first reading was that the icon directories were incomplete).

**Not all of it is the game's own:** 3,536 files on MuMu (in `painting`, `paintingface`, `shipyardicon` and `live2d`)
differ from the game's hash lists or are in none, all written on 2026-09-15 and 09-16, most likely a mod pack copied
onto MuMu then. The counts below include them.

**The skin directories share one key per skin**, the ship's name in pinyin with a skin number (`aidang_2`, `2b_2`,
`zhuzi_2_doa`):

| Directory | Files | MB | Per skin |
|---|---|---|---|
| `painting` | 10,244 | 8,855 | Mostly a pair: `<key>`, the painting's mesh (how its pieces are laid out), and `<key>_tex`, its textures (6,001 `_tex`). Some skins also `<key>_n` (1,335), and a few `_n_hx` (101), `_hx` (97), `_wjz` (58), `_rw` (1), `_shophx` (1). |
| `paintingface` | 2,236 | 1,083 | `<key>`: the faces (expressions) laid over the painting. |
| `live2d` | 260 | 2,912 | `<key>`, a few `<key>_hx` (26). |
| `spinepainting` | 452 | 2,365 | `<key>` and `<key>_res` (212 pairs measured), a few `_hx` (15). `<key>` is small (32 KB on average, the skeleton and animation) and `<key>_res` large (11 MB on average, 1.5 to 40 MB: the textures). |
| `char` | 3,262 | 479 | `<key>`: the chibi sprite. |
| `shipmodels` | 2,547 | 33 | `<key>`. |
| `shipyardicon` | 684 | 43 | `<key>`: the card art (the ship's card in the dock). |
| `herohrzicon` | 180 | 2.5 | `<key>`: the skill image (the wide picture when a skill fires). |
| `squareicon`, `qicon` | 222, 205 | 2.2, 2 | `<key>`: icons (some `qicon` names are numbers). |

**What the key and the suffixes mean** (not checked on a device):

- The key is the ship's name in pinyin: no suffix is the ship's original look, `_<number>` a skin (`aidang_2`), `_g` the
  retrofit, `_h` the oath (wedding) look.
- `_hx`: the "harmonised" version (和谐, the censored one); it appears on painting, live2d, spine and dorm files.
- `_n`: the version shown in the story, without the background.
- Not found: `_wjz` and `_rw`. By their pinyin they may be "without rigging" (无舰装) and "character" (人物); not
  confirmed.

**A painting needs other bundles, listed in a `dependencies` file:** it says which bundles each bundle loads with it,
for example `painting/<key>` its `painting/<key>_tex`. Some list `paintings/<key>` instead, which is what the small
`paintings` directory is for. On MuMu the file is not in the game's storage (not in `AssetBundles`, nor elsewhere under
the game's data directories), so it ships inside the installed app. A mod that replaces a painting has to keep to what
that file says, or bring the bundles it names.

**Next to `AssetBundles`** the game keeps a hash list and a version per download group: `hashes.csv` and
`hashes-cv.csv`, `-dorm`, `-live2d`, `-manga`, `-map`, `-painting`, `-pic`, with `version*.txt` to match (see
[game-hash-manifest-files.md](game-hash-manifest-files.md)). The groups match `splitpack`'s.

**`AssetBundles` is not all of the game:** part of its resources ship inside the installed app itself, and the rest is
downloaded into `AssetBundles` by the game, partly only when it is needed (below).

**Voices and music** are in `cue` (4,969 files, 4.4 GB): `cv-<ship id>.b` per ship (2,792, also `-battle`, `-gift`
...), `bgm-*` (560), `drom3d`/`dorm3d` (1,366), `sfx` and event sounds. Voices are keyed by the ship's number, not by
the skin key.

**`loadingbg`** (24 files) holds the loading screens (`bg_1` to `bg_12`, `bg_build_*`) and the login screens:
`login_0401`, `login_0813`, `login_0820`, `login_20260401us`, `login_20260813us`, `login_260924` (downloaded
2026-09-27, the others 2026-09-13), `login_doa`. The login screens are dated per event, so a mod for "the login screen"
has to pick which one(s) it replaces; no other directory showed such a rotation.

**Deeper trees:** only `dorm3d` (9 levels), `island` (9 levels, 45 subdirectories), `furnitrues` (140 subdirectories,
the game's spelling), `ui`, `chapter`, `extra_page`, `limitchallenge`, `artresource`, `hybridclr` (script DLLs) and
`originsource` (`.cpk` videos) have subdirectories; every skin directory is flat.

**What the mods in use target:** the 38 mods of the test catalog (59 files) use only `live2d` (19), `painting` (17),
`spinepainting` (13), `paintingface` (4), `shipyardicon` (4) and `loadingbg` (2), all in the importer's known list.

**Which files are Unity bundles** (MuMu, 2026-10-27, by each file's first bytes): all of them except those in `cue`
(CRI audio, mostly ACB containers), `originsource` (CRI `.cpk` videos), `hybridclr` (DLLs), `sharecfgdata` (data
tables), `splitpack` and `painting_filte` (text lists), and the shadow maps in `dorm3d` and `island`; see
[mod-type-follows-its-bundles.md](mod-type-follows-its-bundles.md).

**Candidates for further mod kinds**, from what the directories hold: `char` (chibi sprites), `shipmodels`, `cue`
(voices), `bg` and `commonbg` (backgrounds), `gallerypic`, `mangapic`, `storyicon`. Not checked: whether the game
accepts replaced files there the way it does for paintings. Since 2026-11-30 `gallerypic`'s copies of the loading
screens (`bg_*`, with their thumbnails) are loading screens; the game accepts a replaced one there
([loading-screen-mods-and-custom-loading-setting.md](loading-screen-mods-and-custom-loading-setting.md)).

## All directories

Files, size and the first names (alphabetical); MuMu, 2026-10-16.

| Directory | Files | MB | Names |
|---|---|---|---|
| `actgiftpackages` | 6 | 0.4 | skin_card_605082, skin_card_806021, skin_card_818011 |
| `activitybanner` | 18 | 0.9 | activity_auction, activity_boss, activity_escapemanor |
| `activitymedal` | 138 | 1.9 | 5048201, 5048201_l, 5048202 |
| `activityremaster` | 7 | 0.6 | 1, 2, 3 |
| `activityuitable` | 18 | 0.2 | consumption_gem_text, consumption_gem_text_selected, doa_preview_text |
| `actremasterbg` | 7 | 2.9 | 1, 2, 3 |
| `actremastermapbtn` | 9 | 0.1 | 1, 2, 3 |
| `actremastermapbtn_mellow` | 8 | 0.1 | 1, 2, 3 |
| `aircrafticon` | 12 | 0.1 | feiji_dujiajiu1, feiji_emotion, feiji_haorenlichade_m |
| `alm_prune` | 2 | 0 | x1, z1 |
| `artresource` | 34 | 0.6 | al_glow01, al_plane01, al_plane02 |
| `auctionicon` | 160 | 1.6 | 1, 10, 100 |
| `backyardtheme` | 14 | 2.4 | 136, 137, 138 |
| `beachguardgameassets` | 3 | 0 | bullet, char, effect |
| `bg` | 1289 | 543.4 | bg_aircraft_future, bg_alexandria_1, bg_alexandria_2 |
| `boxprefab` | 1 | 0 | event10 |
| `buildingbg` | 7 | 2 | bg_build_re_1000007, bg_build_re_1000027, bg_build_re_1000047 |
| `bulletall` | 48 | 0.4 | paodan_dianzitongjiling, paodan_fanzuiyugaohan, paodan_jishiben_doa |
| `changeskin` | 1 | 0 | changeblackfade |
| `chapter` | 2247 | 162.5 | 16zhang_1x1_1, 16zhang_1x1_2, 16zhang_1x1_3 |
| `char` | 3262 | 479 | 22, 2b, 2b_2 |
| `chargeicon` | 20 | 0.4 | battlepass_winter_1, fudai101, fudai102 |
| `chargo` | 31 | 1.4 | feiji_anyingjiu, feiji_bayinhejiu, feiji_emotion |
| `chatframe` | 7 | 0.2 | 109_other, 109_self, 4th_pop |
| `clutter` | 117 | 26.3 | activity_bg_aprilfool_discovery, activity_bg_aprilfool_final, activity_bg_centaur_award |
| `combatuistyle` | 9 | 0.9 | 112, 114, 115 |
| `commonbg` | 98 | 50.3 | act_boss_bg_1, act_boss_bg_2, act_boss_bg_3 |
| `coreactivityuitable` | 40 | 0.5 | rapidseasidecoreactivityui_subtitle_1_text, rapidseasidecoreactivityui_subtitle_1_text_selected, rapidseasidecoreactivityui_subtitle_2_text |
| `crusingwindow` | 4 | 2 | map_202604, map_202606, map_202608 |
| `cryptolalia` | 2 | 0 | soundstory29_jp, soundstory30_jp |
| `cryptolaliaship` | 2 | 0.5 | 40406, 960010 |
| `cue` | 4969 | 4444.8 | bgm-airraidalarm.b, bgm-azumaster.b, bgm-azumaster-ins.b |
| `dorm3d` | 5946 | 3206 | 20707@amazed_01_fbx, 20707@anger_01_fbx, 20707@answer_01_fbx |
| `dorm3daccompany` | 3 | 0.1 | carwash_accompany, naximofu_accompany_room, yuanchou_accompany_room |
| `dorm3dbanner` | 46 | 6.3 | banner_carwash1, banner_carwash1_shopcard1, banner_carwash1_shopcard2 |
| `dorm3dchar` | 2 | 0 | naximofu, yuanchou |
| `dorm3dcollection` | 60 | 1.1 | 3ddrom_carwash_item1, 3ddrom_carwash_item10, 3ddrom_carwash_item2 |
| `dorm3dholylight` | 2 | 0 | eff_smoke_116, eff_smoke_117 |
| `dorm3dicon` | 35 | 0.4 | 3ddrom_aijier_premiumfurniture2, 3ddrom_aijier_premiumfurniture3, 3ddrom_aijier_premiumfurniture4 |
| `dorm3dins` | 6 | 0.6 | ins_207071, ins_207071_hx, ins_207072 |
| `dorm3dmemory` | 24 | 2.4 | recall_115_info, recall_115_list, recall_125_info |
| `dorm3dphoto` | 8 | 0.6 | photo_drawframe, photo_drawframe_small, photo_film2frame |
| `dorm3dselect` | 22 | 0.8 | apartment_skin_207071, apartment_skin_207071_hx, apartment_skin_207072 |
| `dorm3dskinpart` | 2 | 0 | tsuno, tsuno_close |
| `educatepicture` | 11 | 0.5 | tb_ending1, tb_ending10, tb_ending11 |
| `effect` | 121 | 9.3 | 2b_slash_enemy, 2b_zhanji_all_enemy, 2b_zibao |
| `emoji` | 12 | 2.6 | auction_1, auction_2, auction_3 |
| `enemies` | 30 | 0.3 | dushi_hm, dushi_hm_d_blue, dushi_qz |
| `equips` | 172 | 1.6 | 101604, 101605, 101606 |
| `extra` | 1 | 0 | outline_material |
| `extra_page` | 473 | 68.7 | i_101491, i_102081, i_102091 |
| `furnitrues` | 4022 | 142.7 | 10bng, 10bng_using, 10car |
| `furnitureicon` | 207 | 1.7 | 9haozhishipaiicon, baibanyi3icon, baijiannvpicon |
| `gallerypic` | 156 | 44.6 | bg_1, bg_1_t, bg_10 |
| `gamehallicon` | 1 | 0.1 | songdangao |
| `haixiao_3_doa` | 1 | 4 | haixiao_3_doabg |
| `helpbg` | 24 | 3.2 | auction_help_1, auction_help_2, auction_help_3 |
| `herohrzicon` | 180 | 2.5 | 2b, 2b_2, a2 |
| `hybridclr` | 8 | 1.6 | azurlane.island.dll, azurlane.racingcar.dll, azurlane.timeline.dll |
| `iconframe` | 11 | 0.2 | 1013, 1014, 1015 |
| `independenttex` | 3 | 0.1 | lock_mask, painting_bg, painting_mask |
| `island` | 7725 | 1844.7 | 0, zhaohe, zhenhai |
| `islandphoto` | 2 | 0.1 | 4017, 4018 |
| `item` | 225 | 11.2 | 2b_daoguangzidan01, 2b_daoguangzidan02, 2b_daoguangzidan03 |
| `levelmap` | 15 | 3.7 | map_2010001, map_2010002, map_2020001 |
| `limitchallenge` | 54 | 12.4 | 6_btn_start, 7_btn_start, 7_level_1_selected |
| `linkbutton` | 26 | 0.3 | event_actremaster, event_all, event_auction |
| `linkbutton_mellow` | 28 | 0.4 | event_actremaster, event_all, event_auction |
| `live2d` | 260 | 2912.1 | abeikelongbi_3, abeikelongbi_3_hx, adaerbote_2 |
| `livingareacover` | 22 | 7.3 | 102101_bg_day, 102101_bg_night, 102101_icon |
| `loadingbg` | 24 | 25.8 | bg_1, bg_11, bg_12 |
| `mainuibanner` | 34 | 2.5 | temp10, temp1001, temp1002 |
| `mangapic` | 392 | 266.2 | 1, 10, 100 |
| `map` | 2696 | 94.5 | 12jinjing_01, 12jinjing_02, 12jinjing_03 |
| `medal` | 27 | 0.9 | 9151, 9161, 9171 |
| `medalalbum` | 9 | 0.4 | 50482, 50607, 50616 |
| `memoryicon` | 122 | 7.4 | explorer_baifang1, explorer_baifang2, explorer_baifang3 |
| `memorystoryline` | 4 | 0.1 | interludeone_1, interludeone_2, interludeone_3 |
| `metapainting` | 6 | 0 | 970112, 970211, 970506 |
| `metaship` | 335 | 92.4 | 970101_active, 970101_disactive, 970102_active |
| `metaworldboss` | 4 | 2.1 | 970112, 970211, 970708 |
| `neweducatecommonbg` | 3 | 1 | bg, minigame_bg, tarot_panel |
| `neweducateicon` | 248 | 148.2 | benefit_1_1103, buff_entry_0, buff_entry_1 |
| `orbit` | 37 | 5.1 | shebei_baizhiqiyue, shebei_baizhiqiyueui, shebei_bianhuazheshan |
| `originsource` | 305 | 1177.7 | bg_135.cpk, bg_143.cpk, bg_144.cpk |
| `painting` | 10244 | 8855.3 | 2b, 2b_2, 2b_2_n |
| `painting_filte` | 2 | 0.1 | painting_filte_list_change, painting_filte_list_const |
| `paintingface` | 2236 | 1083 | 2b, 2b_2, a2 |
| `paintings` | 1 | 0.2 | makesi_bj_hx |
| `paintingsother` | 1 | 0.6 | shuixingjinian_alter_pt |
| `plane` | 7 | 0.1 | feiji_huahuanjiu_doa, feiji_hujingjiu_doa, feiji_maxituanreqiqiu |
| `prints` | 1 | 0.1 | ldp_0 |
| `props` | 147 | 1.4 | 100101, 100102, 100103 |
| `qicon` | 205 | 2 | 201, 202, 203 |
| `sfurniture` | 141 | 11.1 | bazimxt, benningdunxunzhang, bidengyi3 |
| `sharecfgdata` | 23 | 84.4 | activity_coloring_template, aircraft_template, barrage_template_1 |
| `shipdesignicon` | 5 | 0.1 | baofengyu, dengken, gaoliang |
| `shipmodels` | 2547 | 32.9 | 22, 2b, 2b_2 |
| `shipyardicon` | 684 | 42.9 | 2b, 2b_2, a2 |
| `shopbanner` | 3 | 0.5 | shop_event_pt, shop_skin3, shop_skin4 |
| `shopbanner_remaster` | 7 | 0.4 | 2, 3, 4 |
| `shoppainting` | 12 | 1.5 | aluomangshi_pt, andelieyam_pt, beiyaenalter_pt |
| `skillicon` | 130 | 1.4 | 106370, 106380, 106390 |
| `spinepainting` | 452 | 2365.1 | 2b_2, a2_2, adaerbote_4 |
| `splitpack` | 6 | 0 | group_cv, group_dorm, group_gallery_pic |
| `spweapon` | 34 | 0.3 | 15060, 15080, 15100 |
| `squareicon` | 222 | 2.2 | 2b, 2b_2, a2 |
| `story` | 1 | 0 | storymap_lianhediguo |
| `storyicon` | 58 | 5.9 | aimannuaier, aimierbeierding_5, asituoliya |
| `storymap` | 1 | 1 | storymap_lianhediguo |
| `strategyicon` | 10 | 0.1 | 201750, 201754, 201755 |
| `tecfateskillicon` | 6 | 0 | skill_180000, skill_18950, skill_18980 |
| `technologyshipicon` | 5 | 0.1 | chara_baofengyu, chara_dengken, chara_gaoliang |
| `template` | 1 | 0 | tasktpl |
| `ui` | 4224 | 1581.2 | 120days, 14days_atlas, 1x1_1banai_2 |
| `world` | 1 | 0 | ship_tpl |
| `xunzhang` | 9 | 0.6 | 9151, 9161, 9171 |

## Not decided

- What this becomes: reference data in the app or importer (for example the skin key and its files per directory), more
  directories in the importer's known list, or only this report.
- Which further mod kinds are worth supporting (chibi sprites, voices, backgrounds), and whether the game accepts
  replaced files in those directories.
- What `_wjz` and `_rw` mark in `painting`, and what `squareicon`, `qicon` and `shipmodels` show in the game.
- Whether the `dependencies` file needs to change for a mod whose painting has more or fewer pieces than the original.
- The same survey on the phone, to compare what it has downloaded.
