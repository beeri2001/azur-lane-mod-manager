# Test the Api on the Raspberry Pi (Linux)

- **Status:** In progress: tested on the Pi and on an x64 Linux, and released with 0.1.5 (2026-12-23); the first update from
  one published release to the next is left
- **Origin:** user, 2026-09-25 ("I do have a Pi, but can't set it up right now, remind me later")
- **Related:** [discovery-port-limit.md](discovery-port-limit.md), [api.md](../api.md)

## Why

Other users may run the Api on a Pi or a home server, and the user could run it on their own Pi so it is always available.
So the Api has to stay cross-platform, and its data lives with the Api.

## What the test covers

- Run the Api on Linux (`net11.0`, ARM64) for the first time.
- Check the mDNS advertising with `Makaretu.Dns.Multicast.New` on Linux (avahi may be running on port 5353).
- Check that the firewall rules in [api.md](../api.md) (`ufw` / `firewalld`) let the phone through.
- A real phone finding it over the LAN (mDNS, then the fallback scan).
- Getting mods onto it with the desktop app's import.
- Optionally a systemd service.

All of it was tested on 2026-12-22, except the firewall rules: the Pi has no firewall set up. The Android app on a phone
finds the mod server by itself, syncs and saves favourites; the desktop app imports into it and restarts it; as a systemd
service it restarts after a crash and stays stopped after a stop; the tests that run on Linux pass on the Pi. The one
bug found, settings files ignored when the mod server was started from another directory, is fixed.

## A Linux release that updates itself

Wanted, after the first release is tested on Windows and Android (user, 2026-12-20). On Windows the tray program and the
launcher replace the mod server's files; on Linux nothing did. It needs:

- the unpacking in the Api's own `Program`, instead of only in the tray program (built, 2026-12-22);
- a start script that swaps the files and starts the mod server again (built, 2026-12-22:
  `Scripts/azurlanemodmanager-api.sh`);
- Linux downloads in the release: two kinds next to the Windows zip and the APK (built, 2026-12-22:
  `Scripts/publish-release.cs`), and a guide for them
  ([Run the mod server on Linux](../../Docs/getting-started.md#run-the-mod-server-on-linux)).

Release 0.1.5 (2026-12-23) is the first one with the Linux downloads. Both files were tested before they were published,
ARM64 on the Pi and x64 on Debian 13 in WSL. The plan, with the decisions and the results:
[../Tasks/linux-release-self-update.md](../Tasks/linux-release-self-update.md).

## Open points

- The first update from one published release to the next, on both systems: only possible once a release after 0.1.5 is
  published. Updates from test builds to the files of 0.1.5 passed.
- The firewall rules in [api.md](../api.md) are not tried on a Linux with an active firewall.
- The desktop app was not tried with the x64 mod server; it was tried with the one on the Pi.
