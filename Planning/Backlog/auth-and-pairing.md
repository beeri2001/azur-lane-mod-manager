# Auth/pairing between devices

- **Status:** Deferred
- **Related:** [architecture-overview.md](../architecture-overview.md) (trust model)

## What

Currently LAN-presence is trust: any device on the same network that finds the Api can use it. Revisit this if the Api is
ever exposed beyond a single home network (for example on a Raspberry Pi or a home server that other people use, see
[pi-linux-test.md](pi-linux-test.md)).
