# Restart the mod server from another machine

- **Status:** In progress: the Api has the routes (2026-11-17); the desktop app does not offer them yet
- **Origin:** user, 2026-11-15 (with the tray's "Open settings file" and "Restart"): a mod server on another machine has
  no tray here, but could be restarted through a request
- **Related:** [auth-and-pairing.md](auth-and-pairing.md), [pi-linux-test.md](pi-linux-test.md),
  [self-update.md](self-update.md), [../api.md](../api.md)

## What

The Windows tray program can restart the Api it runs (2026-11-15).<br>
A mod server on a Raspberry Pi or a home server has no tray on the user's PC, so the idea is an endpoint the desktop app
calls, for example from **Settings**.

## Done (2026-11-17)

Built together with the stop the self-update needs ([self-update.md](self-update.md)), since the two are the same
except for what the program does afterwards (user, 2026-11-17):

- `POST /server/restart` and `POST /server/stop` answer 202 at once; the server stops once the requests in progress
  have finished ([../api.md](../api.md), "Stop and restart").
- A restart builds a new server in the same process, which reads the settings again: the tray program as through its
  menu, and `Program` (the Api on its own, as on Linux) in its own process, so it works without a service manager.
- A stop ends the program: the tray program as through its menu's "Stop", and `Program` with exit code 0, so systemd
  with `Restart=on-failure` leaves it stopped. Nothing on the network can start it again.
- No auth for now (user, 2026-11-17: everything is local only); any device on the network can stop or restart the mod
  server, as it can use every other route ([auth-and-pairing.md](auth-and-pairing.md)).

## Open points

- How the desktop app offers the restart (for example in **Settings**), and how it finds the mod server again if the
  port changed.
- Whether the desktop app offers the stop too: after it, the mod server on another machine has to be started there.
- Trying both on Linux, with the Pi test ([pi-linux-test.md](pi-linux-test.md)).
