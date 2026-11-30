# Create a preview from the bundles for a mod that has none

- **Status:** Done (2026-10-23): built for the import review
- **Origin:** user, 2026-10-22 ("When a mod in the import has no preview, maybe we can create one out of the bundle(s)?")
- **Related:** [bundle-contents-research.md](bundle-contents-research.md), [game-file-from-bundle-contents.md](game-file-from-bundle-contents.md),
  [../importer.md](../importer.md), [../desktop-app.md](../desktop-app.md)

## What

Many downloaded mods come without a preview image. Their bundles hold the pictures the game shows, so the import can
create a preview from them instead of leaving the mod without one.

## Decided (user, 2026-10-22)

- **For a skin, the whole painting**, as the game puts it together, after a prototype showed it can be done.
- **Fallbacks, in this order:** the whole painting; when it cannot be drawn, the largest painting layer the mod brings,
  alone; then the dock card (`shipyardicon`); for a loading or login screen, its `loadingbg` picture, else the
  gallery's copy of a loading screen (`gallerypic`, since 2026-11-30). Otherwise no preview (Live2D and Spine textures
  are sprite sheets, of no use as a picture).
- **A painting that names a layer the mod does not bring** (it relies on the game's own `_tex`) is not drawn half: the
  next fallback is used. Drawing the layers a mod does bring was looked into (2026-11-14) and is not worth it: in
  the downloaded mods, the paintings that miss a layer still bring the character, and all of them have a preview of
  their own ([bundle-contents-research.md](bundle-contents-research.md), "Missing painting layers").
- **Which painting:** the plain one (`x` before `x_n` or `x_hx`), and of those the first by name.
- **Size:** as large as the textures allow: the painting is drawn at the scale where its most detailed layer keeps one
  texture pixel per pixel, never enlarged beyond that. Found while building it: a layer's detail is the texture pixels
  its mesh shows over the rect it covers (its raw size can be far larger than its texture), and a small piece can be
  packed more finely than the game shows it (Amagi (CV) Wedding's background detail made the painting 10,818 pixels
  wide), so the scale is at most the painting's own layout size (one pixel per unit), the size the game lays it out in:
  about 4,000 to 4,600 pixels wide for the paintings tried.
- **When:** in the import review, in the background, for the mods without a preview; the planner stays as fast as it
  is. The review's Import waits, greyed out, until they are created ("Extracting previews: 3 of 10"); a mod's picture
  shows as loading until then (user, 2026-10-23: "extracting" in the app's texts, "created" in the code, never
  "made").
- **A created preview is always used**; it can be replaced or removed later on the mod's details page. The review says
  "Preview extracted from the game files".
- **Trimmed:** the picture is cut to what is drawn; a painting's rect has wide empty margins.
- **Only the import** for now, not the mods already on the mod server.

## The prototype (2026-10-22)

A painting's bundle (`painting/<key>`) holds a prefab: a tree of GameObjects with RectTransforms, some with an Image
component (`m_Sprite`, `m_Color`, and the game's own `mRawSpriteSize` and `mMesh`). The sprite and the mesh sit in a
`_tex` bundle, which the painting names by CAB name among its externals. Drawing it:

- each active GameObject's rect follows from its parent's rect and its own anchors, pivot, anchored position, size and
  scale (Unity's layout); the root's rect is the painting;
- an Image with a mesh: the mesh's vertices are in the sprite's raw size (`mRawSpriteSize`, bottom-left origin), its
  UVs into the (packed) texture; it is drawn scaled from the raw size into the rect;
- an Image without a mesh: the sprite's rect of its texture, over the whole rect;
- in the tree's order, each over the ones before (straight alpha); inactive objects (the face, until the game sets an
  expression) are left out.

Tried on a mod's two paintings (the same as the mod author's own previews) and a game painting with a separate
background piece: about 1 s a painting.

## Built (2026-10-23)

- **Bundles:** `UnityPaintingReader` reads a painting (its prefab, layers, meshes and textures, inline or in the
  bundle's `.resS`) into a `UnityPainting`, or one `_tex` layer alone; `UnityPaintingComposer` draws it (meshes
  rasterized with bilinear sampling, straight-alpha "over", trimmed); `UnityTextureReader` gives a bundle's largest
  texture (the dock card, a background). Textures are decoded by AssetsTools.NET.Texture with the decoder it was
  built against (AssetRipper.TextureDecoder 1.3.0; 2.x fails to load). `PngWriter` writes the PNG itself with .NET's
  zlib, Up-filtered rows: 3 to 5 times faster than StbImageWriteSharp at a painting's size, and a quarter smaller.
- **Importing:** `BundlePreviewCreator` tries the fallbacks in order and gives a `BundlePreview` with its
  `BundlePreviewSource`; `ProposedMod.UseCreatedPreview` turns it into the mod's preview (`IsPreviewCreated`).
- **Desktop app:** the review creates them one per two logical processors at once (measured: processor-bound, about
  150 MB each; 8 at once was four times as fast as one, at 1.7 GB), into `CreatedPreviewStorage` (the data directory's
  `created-previews`, setting `CreatedPreviewsDirectory`). A created preview goes once its mod is uploaded, its failed
  upload is forgotten, or the review is cancelled or followed by another without an upload; `CleanUpCreatedPreviews`
  deletes what is left over (a mod left out of an upload, a review open when the app closed) at the next start. Each
  write gets a name of its own (the proposal's id and a new one), as a failed upload checked again is the same proposal
  in a second review. A mod whose bundles cannot be drawn (whatever the drawing runs into) is left without a preview,
  the others go on.
  A failed upload keeps it (the failed uploads' schema 7).
- **Open, not seen in the paintings tried:** a group's scale (and any rotation) is not passed on to the rects of its
  children, so a scaled group holding fixed-size children would be drawn too large; and when the plain painting misses a
  layer, a complete variant (`x_n`) is not tried before the single-layer fallback.
- **Timings** (Release): 2B 4223×3754 and Amagi 4606×2636 in about 1.7 s each (reading 0.3, drawing 0.8, the PNG
  0.6); tried in the app on the PC.
