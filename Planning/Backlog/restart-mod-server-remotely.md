# Restart the mod server from another machine

- **Status:** Done (2026-12-22): the Api has the routes (2026-11-17), the desktop settings restart the mod server
  (2026-11-30), and it was tried on Linux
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

## Done (2026-11-30)

- **Settings** has a "Restart" button in the mod server's status row, shown while the app is connected (user,
  2026-11-30: in the row, not on the card); it does not ask first, since the mod server comes back by itself.
- The app waits a second, then asks the same address until it answers again (at most 15 seconds), and then searches,
  which finds a mod server that moved to another port ([../desktop-app.md](../desktop-app.md)). It does not check
  that the old server stopped: the tray program is back after about a second (user, 2026-11-30).
- The mod server cards show "Restarting…" until the search ends.
- No stop in the app (user, 2026-11-30): its next search would start the shipped mod server again, so a stop on this
  PC would be a restart.

## Done (2026-12-22)

- Tried on Linux, with the mod server on the Pi as a systemd service: the desktop app's "Restart" brings it back, and
  after a stop it stays stopped ([pi-linux-test.md](pi-linux-test.md)).
