# The discovery scan only tries the default port

- **Status:** Reviewed 2026-09-26; accepted as a known limitation (the UDP beacon below is the real fix, not planned)
- **Origin:** found while building the discovery, 2026-09-25 (user: "make a memory for the limit, we're going to need to check that later")
- **Related:** [pi-linux-test.md](pi-linux-test.md), [architecture-overview.md](../architecture-overview.md)

## What

The Api's port comes from config (`Api:Port`, default 5050, `ApiDiscovery.DefaultPort` in ApiContract), and the Api may run on any
computer (a home server, a Pi), not only the phone owner's PC. The phone's `ApiDiscoveryService` finds it three ways:

1. **mDNS.** The Api advertises its service with the port it really listens on, so a custom port is found without any
   guessing.
2. **The saved address.** An address (host and port) the user typed once is remembered and tried first on every start.
3. **A fallback scan** of the gateway plus the local /24, only when mDNS found nothing within 3 seconds (built for the MuMu
   emulator, where mDNS does not work: `NsdManager` fails with `InternalError` there, and for routers that block multicast).
   With no port information at all, it asks `DefaultPort` on each address.

## The remaining gap

Only where mDNS does not work **and** the Api's port is not the default: the scan cannot find it. The user types the address
with the port once ("Mod server address" in the settings; the dialog says the port can be added, `192.168.1.20:6000`), and it is remembered. The gap
that stays is a host whose IP changes later while mDNS still does not work and the port is custom: then the address has to be
typed again.

## Decision (user, 2026-09-26)

Not changed. Scanning the remembered port as a second port was tried on paper and dropped: it only helps in that last, narrow
case, and it doubles the connection attempts in the scan, which once starved the thread pool (254 failing connections made
the library wait about 10 s for a thread; the scan is now capped at 16 in flight and checks with a plain TCP connect first,
and any change to it has to be measured again).

## Options if it ever matters

- A UDP beacon that carries the real port (a new mechanism in the Api and the phone, and firewall handling; it would also fix
  the first-run gap).
- Scan a small list of ports (more probes, still misses arbitrary ports).
- Have the Api also answer on the default port with the real port.
- Drop the configurable port.

Also still open around the same feature: the Linux run of the Api ([pi-linux-test.md](pi-linux-test.md)), the default
Windows firewall rule / Public-network handling.
