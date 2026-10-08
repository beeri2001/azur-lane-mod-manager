# Shizuku artifacts

Binary `.aar` files from Maven Central, group `dev.rikka.shizuku`, version **13.1.5**. Do not edit.
Each file matched the SHA-1 published next to it on Maven Central when it was added.

| File | Source | SHA-256 |
|---|---|---|
| `api-13.1.5.aar` | https://repo1.maven.org/maven2/dev/rikka/shizuku/api/13.1.5/api-13.1.5.aar | `4def9bde498ef8626614c2fc5db9af4749c86f16f6c33e3f5658d35e70bab59b` |
| `aidl-13.1.5.aar` | https://repo1.maven.org/maven2/dev/rikka/shizuku/aidl/13.1.5/aidl-13.1.5.aar | `33fe7191cdd69fcb66d649264f3b0c47acb2f3d6343afc05b98dbbff6f221963` |
| `shared-13.1.5.aar` | https://repo1.maven.org/maven2/dev/rikka/shizuku/shared/13.1.5/shared-13.1.5.aar | `4659642c9339be0a26e9c65bb8648f7ad6d8f4a465f557993ccbc78802381635` |
| `provider-13.1.5.aar` | https://repo1.maven.org/maven2/dev/rikka/shizuku/provider/13.1.5/provider-13.1.5.aar | `b0f18cd9812464ec171c53cac93a819fe411718a3965c311f01eb4de265381b3` |

The `api` artifact depends on `aidl` and `shared`; `provider` depends on `api`. All four are bound together in one assembly.
To upgrade, download the new version's files, replace these, update the versions in the `.csproj`, and update this table.
