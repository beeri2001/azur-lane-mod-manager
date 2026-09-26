# The discovery scan only tries the default port

- **Status:** Open, to check later
- **Origin:** found while building the discovery, 2026-09-25 (user: "make a memory for the limit, we're going to need to check that later")
- **Related:** [pi-linux-test.md](pi-linux-test.md), [architecture-overview.md](../architecture-overview.md)

## What

The Api's port comes from config (`Api:Port`, default 5050, `ApiDiscovery.DefaultPort` in Core). The phone's
`ApiDiscoveryService` finds it two ways: mDNS (which carries the real port) and a fallback scan of the gateway plus the
local /24 (built for the MuMu emulator, where mDNS does not work: `NsdManager` fails with `InternalError` there).

**The scan only asks `DefaultPort`**, so if someone changes `Api:Port`, an environment without working mDNS (the emulator,
routers that block multicast) will not find the Api automatically; only the manual "Server address" button (which accepts
`ip:port`) or a saved address works.

The goal is discovery that works out of the box with no manual address lookup; this is a known gap in that goal.

## Options

- Scan a small list of ports.
- Have the Api also answer on the default port with the real port.
- A UDP beacon that carries the port.
- Drop the configurable port.

Also still open around the same feature: the Linux run of the Api ([pi-linux-test.md](pi-linux-test.md)), the default
Windows firewall rule / Public-network handling.
