# Test the Api on the Raspberry Pi (Linux)

- **Status:** Waiting for the user to set the Pi up
- **Origin:** user, 2026-09-25 ("I do have a Pi, but can't set it up right now, remind me later")
- **Reminder:** remind the user at a sensible moment (when the Api, discovery or sync work resumes, or before merging the discovery work), not on every message
- **Related:** [discovery-port-limit.md](discovery-port-limit.md), [api.md](../api.md)

## Why

Other users may run the Api on a Pi or a home server, and the user could run it on their own Pi so it is always available.
So the Api has to stay cross-platform, and its data lives with the Api.

## What the test covers

- Run the Api on Linux (`net11.0`, ARM64) for the first time.
- Check the mDNS advertising with `Makaretu.Dns.Multicast.New` on Linux (avahi may be running on port 5353).
- Check that the firewall rules in [api.md](../api.md) (`ufw` / `firewalld`) let the phone through.
- A real phone finding it over the LAN (mDNS, then the fallback scan).
- Getting mods onto it: the upload endpoints are not built, so copy directories and run `import` on the Pi.
- Optionally a systemd service.

## A Linux release that updates itself

Wanted, after the first release is tested on Windows and Android (user, 2026-12-20). On Linux the mod server already
finds and downloads a new release, but nothing replaces its files: on Windows the tray program and the launcher do that,
so `POST /server/update` answers 501 on Linux. It needs:

- a Linux download in the release: a new kind next to the Windows zip and the APK (`ReleaseFileKinds`,
  `Scripts/publish-release.cs`), and `ServerUpdateFinder` choosing the zip of the system it runs on;
- the unpacking in the Api's own `Program`, instead of only in the tray program;
- something that swaps the files and starts the server again: a launcher for Linux, or systemd.

## When reminding

Offer to prepare what the user needs to bring: the publish command for `linux-arm64` and a short setup checklist, so the
test is quick.
