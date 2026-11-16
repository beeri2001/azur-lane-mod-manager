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
- Check the `firewall` command output (`ufw` / `firewalld`).
- A real phone finding it over the LAN (mDNS, then the fallback scan).
- Getting mods onto it: the upload endpoints are not built, so copy directories and run `import` on the Pi.
- Optionally a systemd service.

## When reminding

Offer to prepare what the user needs to bring: the publish command for `linux-arm64` and a short setup checklist, so the
test is quick.
