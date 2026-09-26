# Start the discovery's fallback scan sooner

- **Status:** Idea (small); waiting for a decision, optionally after measuring how long mDNS takes on the phone
- **Origin:** user, 2026-09-26 ("how long does the mDNS scan take on average? Can we start the backup scan faster than 3 seconds?")
- **Related:** [discovery-port-limit.md](discovery-port-limit.md), [pi-linux-test.md](pi-linux-test.md)

## What

`ApiDiscoveryService` looks for the Api with mDNS, and with a fallback scan when mDNS has found nothing after `ScanDelay`
(3 seconds). The delay is a head start for mDNS, so a normal network does not get 254 probes and the extra load whenever mDNS
would have answered anyway. The 3 seconds was a guess; it has not been measured.

- **mDNS time:** not measured. On the MuMu emulator mDNS never works (`NsdManager` fails with `InternalError`), so every
  discovery there comes from the scan; on the phone only the "found" log line was seen, not how long it took.
- **Effect:** on the emulator (and on networks that block multicast) the Api is only found after at least 3 seconds plus the
  time until the scan reaches it.

## Options

1. **A shorter delay** (for example 1 second). Simple; mDNS would rarely be beaten if it answers in about a second.
2. **Two stages (the suggestion):** ask the saved address and the gateway at once (two or three probes, no measurable load),
   and start the full /24 scan after the delay. On the emulator the gateway is the host computer, so the Api would be found in
   about a second; on a normal LAN nothing changes and mDNS keeps its head start. The scan already tries the gateway first, so
   the change is small.
3. **Start the full scan at once**, still capped at 16 connections in flight. The fastest, but it brings back the risk of the
   scan starving the thread pool (254 failing connections once made the library wait about 10 seconds for a thread), so it
   would have to be measured again.

## Before deciding (optional)

Measure how long mDNS takes on the real phone: the time from app start to the "Found ... (mDNS)" log line over about ten cold
starts (needs the phone's wireless-debugging address), and pick the delay from that.

## Notes

Whatever changes in the scan has to be checked for thread-pool pressure again: open the mod library during the scan and check
that it loads as fast as without a scan.
