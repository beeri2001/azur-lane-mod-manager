# Restart the mod server from another machine

- **Status:** Deferred
- **Origin:** user, 2026-11-15 (with the tray's "Open settings file" and "Restart"): a mod server on another machine has
  no tray here, but could be restarted through a request
- **Related:** [auth-and-pairing.md](auth-and-pairing.md), [pi-linux-test.md](pi-linux-test.md), [../api.md](../api.md)

## What

The Windows tray program can restart the Api it runs (2026-11-15).<br>
A mod server on a Raspberry Pi or a home server has no tray on the user's PC, so the idea is an endpoint the desktop app
calls, for example from **Settings**.

## Why it waits

- **Auth comes first.** Any device on the network can use the Api ([auth-and-pairing.md](auth-and-pairing.md)), so a
  restart endpoint would let any of them restart it.
- **Few cases need it.** The usual reason to restart is a changed settings file, and editing that file already needs
  the other machine. When the port is in use, the mod server is not running, so no request reaches it.
- **A plain Api cannot restart itself.** The tray builds a new `ApiServer` in its own process; `Program` (the Api on its
  own, as on Linux) would have to do the same, or exit and leave starting it again to a service manager such as
  systemd.

## Open points

- Whether the endpoint rebuilds the server in the process or exits for the service manager.
- How the desktop app shows the restart, and how it finds the mod server again if the port changed.
