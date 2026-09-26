# Start the discovery's fallback scan sooner

- **Status:** Done (2026-09-26): the gateway is asked at once; the rest of the scan still waits for mDNS. mDNS measured on the phone: found about when the first window appears, so within a fraction of a second of the search starting (see below); shortening `ScanDelay` is left open.
- **Origin:** user, 2026-09-26 ("how long does the mDNS scan take on average? Can we start the backup scan faster than 3 seconds?")
- **Related:** [discovery-port-limit.md](discovery-port-limit.md), [pi-linux-test.md](pi-linux-test.md)

## What

`ApiDiscoveryService` looks for the Api with mDNS, and with a fallback scan when mDNS has found nothing after `ScanDelay`
(3 seconds). The delay is a head start for mDNS, so a normal network does not get 254 probes and the extra load whenever mDNS
would have answered anyway. The 3 seconds was a guess. On the MuMu emulator mDNS never works (`NsdManager` fails with
`InternalError`), so the Api used to be found only after at least 3 seconds plus the time until the scan reached it.

## Done (option 2, chosen by the user)

- At the start of a search the service now also asks the **gateway** at once (`AskGatewaysAsync`): two or three probes, no
  measurable load. On the emulator the gateway (`10.0.2.2`) is the host computer, so the Api is found right away. The
  saved address was already tried at once.
- The scan of the rest of the subnet still starts after `ScanDelay` and skips the gateway (`GetSubnetAddresses`), with the
  same limit of 16 probes in flight. The scan code was split into `AskAddressesAsync` (asks a list of addresses), used by both.
- The log line of a find names the route (`gateway`, `network scan`, `saved address`, mDNS).

## Checked (MuMu, test catalog)

- Two sets of six cold starts: the Api was found through the `gateway` route every time the app came up, within about a
  second of the process starting, and 0.25 s before the first window appeared when the emulator was slow to start the app (the
  app itself took 1 to 7 seconds to show its window on some runs; that is the emulator starting a Debug build, not discovery).
- With no Api running: the full scan still runs (252 more addresses: the subnet without the phone itself and the gateway),
  and the mod library opened while it ran, with all its cards and its six columns, as fast as without a scan (no thread-pool
  starvation).

## Measured on the real phone (Samsung SM-A566B, home Wi-Fi, 2026-09-26)

10 cold starts with the test Api on the PC: the Api was found through **mDNS** every time, 1.65 to 1.79 seconds after the
process started (median 1.68 s), which is about when the first window appears (1.66 to 1.75 s). So mDNS answers within a
fraction of a second of the search starting, and the gateway probe (the router, where no Api runs) changed nothing. The
guess of 3 seconds for `ScanDelay` is about ten times what mDNS needed on this network. Other networks and routers may be
slower, so it was not shortened yet.

## Not done

- Choosing `ScanDelay` from the data: for example 1 to 1.5 seconds would still leave mDNS a generous head start here. It only
  matters on networks where mDNS does not work (the emulator is already covered by the gateway probe), so it is a small gain;
  decide if it is worth it.
- Starting the whole scan at once (option 3): rejected for now, it would bring back the risk of starving the thread pool.
