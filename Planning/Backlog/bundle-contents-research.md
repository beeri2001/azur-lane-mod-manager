# What is inside Azur Lane's bundles

- **Status:** Researched and prototyped (2026-10-22): what the bundles hold, how Unity versions affect them, how mods
  differ from the game's files; decided to read them through AssetsTools.NET; the first piece, reading a bundle's
  identity, is built ([game-file-from-bundle-contents.md](game-file-from-bundle-contents.md))
- **Origin:** user, 2026-10-21 ("research the bundle files, see what we can find in them"), after the signature check
  ([game-file-signature-check.md](game-file-signature-check.md))
- **Related:** [assetbundles-directory-survey.md](assetbundles-directory-survey.md) (what the game's directories hold),
  [game-file-from-bundle-contents.md](game-file-from-bundle-contents.md), [determine-ship-from-files.md](determine-ship-from-files.md)

## What

Look inside the bundle files themselves, not only at their names and directories: what a bundle holds, whether it says
which game file it is and what it needs, and how a mod's bundle differs from the game's own.

## How it was done

Read-only, with a throwaway reader on the PC (not in the repository) and later with `UnityBundleIdentityReader`: the
bundles of the test catalog's 5 mods, and the game's own bundles for the same paths, copied from MuMu (EN client).
The game's files on MuMu were first checked against the game's hash lists (`hashes*.csv`, path, size and MD5 per file):
several were earlier mod installs and were removed, so the game downloaded its own files again. The reader unpacks the
bundle, reads the Unity files inside it with their type trees, and prints the objects.

## Findings

**The container.** Every file is a UnityFS bundle, format 8 (Unity 5.x and later). Its block index (which blocks and
which files the bundle holds) is LZ4-compressed; the data blocks are LZ4 (most bundles) or LZMA (the shipyard icons and
some `_rw_tex` and `_hx_tex` textures). Nothing is encrypted. The block index sits right after the header (padded to 16
bytes, and the data padded to 16 bytes after it) or at the end of the file; both kinds occur.

**Bundles without an engine version (found 2026-11-17, MuMu).** Some bundles, by the look of it the ones the game built most recently, hold `0.0.0` in their header where the others hold the engine version.
Of the skin directories, `painting` had 667 of 10,435 such bundles, `paintingface` 110 of 2,264, `live2d` 16 of 264, `spinepainting` 52 of 467, `shipyardicon` 99 of 683, `char` 99 of 3,283, and the small icons about half (`squareicon`, `herohrzicon`, `qicon`).
Some other bundle tools take such a bundle for an encrypted one and refuse it, but it is not encrypted: the identity reader reads its game path (with `0.0.0` as its engine version), and the texture reader reads its pictures correctly.
Found with the loading screens ([loading-screen-mods-and-custom-loading-setting.md](loading-screen-mods-and-custom-loading-setting.md)).

**The Unity version** is per bundle: 2020.3.48f1, 2022.3.51f1 or 2022.3.62f3, all three in the game itself. The game
rebuilds a bundle when its content changes, so an untouched older bundle keeps the older version: Amagi CV's wedding
texture (`painting/tiancheng_cv_h_tex`) is 2022.3.62f3 today, its painting (`painting/tiancheng_cv_h`) still 2022.3.51f1.

**Each bundle names itself.** One Unity file per bundle, named `CAB-` and a 32-digit hash, holds an `AssetBundle`
object with:

- **its bundle name, which is its game path** (`painting/duyisibao`, `shipyardicon/tiancheng_cv_h`,
  `live2d/dewenjun_2`), without the `AssetBundles/` root;
- the assets it holds, by their path in the game's project (`Assets/Prefab/Painting/duyisibao.prefab`,
  `Assets/ArtResource/Atlas/Paintings/duyisibao.png`);
- **the bundles it depends on, by their CAB name** (`cab-7c5a1430...`), the same names as the depended-on bundles' own
  Unity files, in lower case.

**Mods keep the game path, and not always more.** 26 mod bundles were compared with the game's genuine bundle for the
same path (Devonshire's Live2D, Duisburg's default skin and her animated skin, Amagi CV's wedding skin, Admiral
Hipper's painting). All 26 name the same game path. Beyond that, they are of two kinds:

- **Edited in place** (10 of 26: the Live2D, the animated skin's `spinepainting` bundles, all of Amagi CV's wedding):
  the same CAB name, Unity version, dependencies and asset paths as the game's bundle; only the content differs (other
  pictures, sometimes another texture format). When the game has since rebuilt its bundle in a newer Unity, the mod
  keeps the older version and the CAB name stays the same (three of Amagi CV's bundles: the mod 2022.3.51f1, the game
  2022.3.62f3).
- **Rebuilt in a Unity project** (16 of 26: Duisburg's paintings and faces of both skins, Admiral Hipper's painting): a
  CAB name of its own, Unity 2020.3.48f1 where the game has 2022.3.51f1, the asset paths in lower case, and
  dependencies on the mod's own bundles by their new CAB names. The game's `painting/duyisibao` depends on 3 bundles;
  the rebuilt one on 2, both its own textures (every rebuilt painting drops the bundle that the game's paintings share,
  `cab-53dec45a...`).
- One mod can hold both kinds: Duisburg's animated skin is edited in place in `spinepainting/` and rebuilt in
  `painting/`.

So:

- the game file a bundle replaces can be read from the bundle itself, whatever the file is called on disk;
- the CAB name does not tell whether two bundles are the same game file; the game path does;
- asset paths have to be compared without regard to case;
- a rebuilt mod's painting needs that mod's own texture bundles (by their CAB names): installing only some of its files
  leaves the painting pointing at bundles that are not there. A mod edited in place can be mixed with the game's files.
- Some dependencies are bundles outside the mod (one CAB of `painting/tiancheng_cv_h`, four of
  `spinepainting/duyisibao_2`, and `cab-53dec45a...`, which many of the game's paintings share): shared bundles of the
  game. Which ones was not looked up.
- The game's CAB names are the MD5 of the bundle name, so a CAB name can be looked up in the hash lists' paths
  (2026-11-14): `cab-53dec45a...` is `custom_builtin`, `cab-cc5b03ef...` is `painting/touming_tex`.

**What the kinds of bundles hold:**

| Bundle | Objects | Notes |
|---|---|---|
| `painting/<key>` | a prefab: GameObjects with RectTransforms, MonoBehaviours | The layout of the painting; the pieces are named (`face`, `duyisibao_rw`, `wedding`, `kanban` ...). Depends on the `_tex` bundles. |
| `painting/<key>_tex`, `_rw_tex`, `_n_tex` ... | one Texture2D, one Sprite, often one Mesh | The picture (for example 2048×980), with a mesh that cuts it into its visible shape. `_rw_tex` is the character, `_tex` the rigging around it; some paintings name the character's layer otherwise (New Jersey's is `xinzexi_renwu_tex`). |
| `paintingface/<key>` | a Texture2D and a Sprite per expression (`1` ... `10`) | The faces laid over the painting, each a small picture (139×143 to 455×435). |
| `shipyardicon/<key>` | one Texture2D, one Sprite | The dock card (192×252, 216×288). |
| `spinepainting/<key>` | a prefab with Spine components | Depends on `<key>_res`. |
| `spinepainting/<key>_res` | Texture2Ds (up to 4096×4096), Spine atlas and skeleton (`.atlas.txt`, `.skel.bytes` as TextAssets), Materials | |
| `live2d/<key>` | a prefab of about 1,450 GameObjects, meshes, animation clips, two textures (4096² and 2048²) | One bundle holds the whole Live2D model. |

**The pictures** are stored as RGBA32 (uncompressed), ETC2_RGBA8, ASTC 4×4 or ASTC 6×6, in the bundle's resource part
(`.resS`) or inline. RGBA32 can be shown as it is; ETC2 and ASTC need decoding first.

**The game's data tables are not bundles.** `sharecfgdata/ship_data_statistics` and `ship_data_template` (the likely
home of ship names and skins) are in a format of the game's own, with no readable text at all. They were not looked
into further.

**The `dependencies` file** (which bundles a painting loads with it) is not in the game's storage on MuMu (looked for
again 2026-10-22: `files/` holds `AssetBundles`, the hash lists and the version files, nothing more), so it ships inside
the installed app. The CAB names inside the bundles carry the same information per bundle.

**The hash lists** (`files/hashes*.csv`) give the path, size and MD5 of the game's painting, Live2D and other bundles,
but not of the shipyard icons, so an icon cannot be checked against them.

## Missing painting layers (looked into 2026-11-14)

A created preview is the whole painting only when the mod brings every layer bundle its painting names
([previews-from-bundles.md](previews-from-bundles.md)); otherwise `UnityPaintingReader` reports `LayerMissing` and the
import falls back to the largest layer. Checked read-only on about 1,600 downloaded mods that hold a painting, with
`UnityPaintingReader` on each mod's plain painting:

- 1,503 are drawn whole; 91 report `LayerMissing`.
- Of those 91, most bring the character (`_rw_tex`) and a changed painting, but not the rigging (`<key>_tex`), which
  stays the game's own; a few miss a smaller piece (`_front_tex`, `_bg1_tex`). None misses the character, so the
  fallback already shows the character's layer.
- All of them come with a preview image of their own, so the import does not create one for them.

**`painting/touming_tex`** ("touming": transparent) is a shared game bundle with a 4×4 picture and no visible pixel.
The game's paintings point the layers that one version does not show at it (`xinzexi_n` points `xinzexi_front` and
`xinzexi_n` there). About 1,100 mod paintings depend on it; mods never bring it, as the game has it. About 100 `_n`
variants miss nothing else, but no plain painting is held up by it alone, so treating it as an empty layer would change
no preview. 105 mod paintings point those layers at `cab-ca073fc8...` instead, a bundle that is neither in the game's
hash lists nor in any downloaded mod; their own dependencies name `painting/touming_tex`, so it is most likely left
over from the tool the mods were built with.

**New Jersey and Ägir** read and draw whole from the game's own files, once every layer they name is there: New Jersey
has `xinzexi_renwu_tex` (the character), `_jz1_tex`, `_jz2_tex` and `_front_tex`, Ägir `aijier_bg1_tex`. An earlier
`LayerMissing` came from a copy that left those out, not from the reader.

## Unity versions (looked into 2026-10-22)

- **The bundle format is stable.** All three Unity versions in the game write the same container (UnityFS, format 8).
  Within it, each Unity file carries a type tree (a description of its own layout) for every kind of object it holds,
  and Azur Lane's bundles keep them. A reader that follows the type trees reads any version without knowing the classes
  beforehand: 2022.3.62f3 appeared in the game during this research and `UnityBundleIdentityReader` read it unchanged.
  One change caught the throwaway reader out: the padding of the block index (flag `0x200`), which Unity added in a
  patch release, and which a reader has to follow.
- **Unity loads older bundles, not newer ones.** A bundle built with an older Unity usually loads in a newer one (the
  type trees map the old layout onto the new classes); one built with a newer Unity does not load in an older one. So a
  mod made from the game's current files keeps working after the game moves to a newer Unity, as far as the format goes.
- **What breaks mods is the game, not Unity.** The game's update of 2024-05-21 changed how its paintings are built
  (their files and meshes), and mods made before it no longer matched (not checked here). A mod is bound to the version
  of the game's bundle it was made from: its dependencies and its layout.
- **What the app could do with that:** compare a mod's bundle with the game's current bundle for the same path
  (dependencies, Unity version, the layout of a painting) and say when a mod was made for an earlier version of the
  game's file.

## What it could become (not decided)

1. **Reading a bundle's identity** (bundle name, CAB name, dependencies, Unity version) in the `Bundles` project: built
   ([game-file-from-bundle-contents.md](game-file-from-bundle-contents.md)). The importer and the details page could
   take a dropped file's game path from inside it, and say when a file does not belong where it is put.
2. **Checking a mod's dependencies**: warn when a painting depends on a bundle the mod neither brings nor can find in
   the game (by CAB name), for example when only part of a rebuilt mod is installed.
3. **Previews from the bundles**: a mod without a preview image could get one from its `_tex` or `shipyardicon`
   texture. RGBA32 is simple; ETC2 and ASTC need a decoder, and a painting's mesh decides which part of the texture
   shows.
4. **Ships**: the skin key (`duyisibao_2`) is in every bundle name, but the ship's English and Japanese names are not in
   the bundles that were read: [ships-reference-data.md](ships-reference-data.md).

## Prototyping plan: own reader or the library (user, 2026-10-22: not decided, prototype both)

Two throwaway prototypes (console programs outside the solution), each taken as far as it gets, on the same files: the
test catalog's mod bundles and the game's own bundles copied from MuMu (both Unity versions then known, LZ4 and LZMA,
painting, paintingface, shipyardicon, spinepainting, live2d).

| Step | Own reader | The library |
|---|---|---|
| 1. Identity: bundle name, CAB name, dependencies, Unity version, asset paths | Port the research reader to C#: the container, LZ4, LZMA (needs a decoder), the Unity file and the type trees. | Open the bundle, read the `AssetBundle` object. |
| 2. A texture to a PNG (`shipyardicon`, a `_tex`) | RGBA32 by hand; ETC2 and ASTC need decoders, probably where this side stops. | Through its texture package, all formats. |
| 3. A painting put together from its textures and meshes, as a preview | Only if step 2 got there. | Read the meshes and place the pieces. |
| 4. Change a bundle: put a PNG into a `shipyardicon` bundle and save it | Not attempted: writing bundles is out of scope for an own reader. | Replace the texture and write the bundle; check that it reads back, then (with the user) install it on MuMu and look in the game. |

Measured each time: whether every test file reads, in both Unity versions; how much code it took; the time per file
(and, estimated, for the 58,000 files of a whole game); and for the library its size, whether it runs in the phone app
on Android (any native parts of the texture decoding) and in the Api on Linux (the Pi), and its license.

## Prototype results (2026-10-22)

Both prototypes ran on the test catalog's mod bundles and MuMu's files for the same paths (39 files; most of MuMu's
turned out to be earlier mod installs, see above), and on 1,084 of the game's bundles copied from MuMu (all 684 shipyard icons and 400 paintings, 420 MB).

| Step | Own reader | The library (AssetsTools.NET) |
|---|---|---|
| 1. Identity | Every bundle, with the same results as the library: about 290 lines, plus an LZMA decoder (a package of 2.5 MB, or a ported decoder of several hundred lines). | Every bundle, a few lines of code. |
| 2. Texture to PNG | Not attempted (ETC2 and ASTC decoders would be a project of their own). | ASTC 4×4, ASTC 6×6, ETC2 and RGBA32 all decoded correctly, a large texture well within a second or two. |
| 3. Painting from texture and mesh | Not attempted. | The rigging of a Duisburg painting (a mod's) rebuilt correctly from its packed texture and its mesh (about 100 lines of drawing triangles). A whole painting also needs its layers (`_rw_tex`, the character; `_tex`, the rigging) put together as the painting's prefab lays them out: not done. |
| 4. Change a bundle | Out of scope. | A picture put into a `shipyardicon/duyisibao` bundle (a mod's) as RGBA32 and the bundle written again: it reads back with the same CAB name, bundle name and assets, and the game shows it on Duisburg's dock card (tried on MuMu with the user, 2026-10-22). Encoding to ETC2 or ASTC needs native libraries the package does not ship; RGBA32 needs none, and mods use it. |

**Speed, on the 1,084 game bundles:** the library is several times faster when it reads only the blocks it needs instead
of unpacking every bundle. That works for LZ4 and uncompressed bundles but not for LZMA (about a quarter of these files),
which have to be unpacked, slowest for a large `_rw_tex`. The own reader is about as fast as the library unpacking
everything. An import of a few thousand files therefore takes from seconds to a good part of a minute, mostly in large
LZMA textures; reading files in parallel would shorten it. Speed is no reason for an own reader.

**Size and platforms:** the library, its texture package and the texture decoder are about 0.5 MB, all managed .NET
Standard 2.0 code under the MIT license, nothing native for reading or decoding. Running them in the phone app (Android)
and in the Api on Linux is not tried yet.

**Maintenance (checked 2026-10-22):** AssetsTools.NET (MIT, NuGet 3.0.5) had commits in August and September 2026, mostly
by its one maintainer with outside contributions. The texture decoder it uses (AssetRipper's TextureDecoder, MIT,
2.6.3 of August 2026) is maintained as part of a larger project. The texture package asks for decoder 1.3.0 or newer,
but it does not work with the current one: the decoder's 2.x changed its types, and the texture package then fails to
load them (found 2026-10-22, while building previews from the bundles). The package's own 1.3.0 is used.

**Found on the way:** the Unity file's header (version 22) ends with an 8-byte field, not a 4-byte one; and the game's own
`painting` directory holds a stray PNG, so a game directory can hold files that are not bundles.

## Decided (user, 2026-10-22)

`AzurLaneModManager.Bundles` uses the library (AssetsTools.NET, with its texture package and a current texture decoder);
no own reader. The apps only use it through the `Bundles` project, so the library could be replaced or forked there
alone. The first piece, reading a bundle's identity with tests, is built (`UnityBundleIdentityReader`); whether it runs
in the phone app is not checked yet.
