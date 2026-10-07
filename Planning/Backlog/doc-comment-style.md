# Doc comments: references instead of code markup

- **Status:** Done (2026-10-07): every `<c>` replaced; new code follows the rule already (the importer's plan types,
  2026-10-02)
- **Origin:** user, 2026-10-02 ("Don't use `<c>` and `&gt;` / `&lt;` in comment summaries. Use `<see cref="" />` where
  possible. Use `<paramref ... />`. Create a backlog item to check for this retroactively.")
- **Related:** [exceptions-in-doc-comments.md](exceptions-in-doc-comments.md), [explicit-enum-values.md](explicit-enum-values.md)

## What

Doc comments refer to code elements with `<see cref="..."/>` and to parameters with `<paramref name="..."/>`. They do
not use `<c>...</c>`, and no escaped angle brackets (`&lt;`, `&gt;`) for placeholders such as a path pattern: describe
the pattern in words instead.

## Done (2026-10-07)

- The 28 uses of `<c>` (there were no `&lt;`/`&gt;`) in 16 files are gone. A code element the project can reference
  became a `<see cref="..."/>` (for example `ModMetadata`, `ModDirectoryLayout.PreviewFileName`,
  `AzurLaneFileConstants.AssetBundlesDirectory`, `ModListStatus.BrokenInstall`). A literal value (a route, a
  configuration key, an example path, a content type) is now written in double quotes. A name the project cannot
  reference (MAUI's `MainThread` from Core, the MobileApp's `ModListItem` from ModInstall, a removed property) is plain text.
- Doc comments were searched for type names written as plain text; one became a `cref` (`BundleInfo` in
  `BundleFileScanner`), the others are directory names or names that cannot be referenced.
- The one `<code>` block (the example directory tree in `ModDirectoryLayout`) stays: it is a multi-line example, which is
  what `<code>` is for.
- Seven older crefs that resolved to nothing were fixed. A member inherited by `Mod` has to be referenced on the type
  that declares it (`ModMetadata.SubCategory`, `ModMetadata.Id`, not `Mod.SubCategory`), and a type in another
  namespace needs its `using` (`DirectoryScanner`, `LooseBundleRecognizer`).

Since 2026-10-07 every build checks the doc comments: `Directory.Build.props` turns on `GenerateDocumentationFile`, so a
cref that resolves to nothing (CS1574) or a method that documents only some of its parameters (CS1573) fails the build.
Only the warning for a member without a doc comment (CS1591) is switched off. Turning it on needed eight missing
`param` tags (`RelayCommand`, `AsyncRelayCommand`, `ModImporter.ImportAsync`).
