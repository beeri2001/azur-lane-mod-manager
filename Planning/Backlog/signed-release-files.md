# The apps trust only files the release signed

- **Status:** Not planned (2026-11-17): noted, not to fix yet (user)
- **Origin:** review of [self-update.md](self-update.md), 2026-11-17
- **Related:** [self-update.md](self-update.md), [release-structure.md](release-structure.md)

## What

In the self-update design only the Api checks a release's files against GitHub's digest. The apps check what the mod
server they found tells them, and they find it on the network (mDNS or a scan of the subnet), on "Version mismatch"
also one of another build. So any machine on the network that answers as a mod server can serve a zip, which the
desktop app unpacks and the launcher runs.

On Android the signing key stops a foreign APK, but not an older one signed with the same key: `ApplicationVersion`
is `1` in both apps, so an older APK installs over a newer one.

## Proposal (from the review)

- The release tool signs a small manifest (ECDSA, with a key kept outside the repository like the APK's keystore):
  the tag, the commit, a version number that only rises, and each file's SHA-256.
- The apps and the launcher carry the public key and check the manifest before they unpack or install anything, and
  refuse a version lower than their own.
- The apps offer "Update" only once the manifest is checked, so a false mod server cannot even start a download.
- The Android app gets a rising `ApplicationVersion` (goes with the version numbers in
  [release-structure.md](release-structure.md)).
