Discovering Android adb instances on the network
=================================================

Goal: get a list of devices adb can connect to (phones, emulators) without
typing ports by hand. A device is only found by the method that matches how it
exposes adb, so several methods are combined.


1. mDNS: phones with Wireless debugging (Android 11+)   [verified]
------------------------------------------------------------------
adb has a built-in mDNS backend. Devices with Developer options ->
Wireless debugging turned on advertise themselves on the LAN.

    adb mdns check       (is the mDNS backend running?)
    adb mdns services    (list what has been heard)

Example output from the development machine:

    adb-RZGYB26ZVGL-fkw9Uz  _adb-tls-connect._tcp  192.168.178.88:37687

- _adb-tls-connect._tcp  -> ip:port that `adb connect` can use directly.
- _adb-tls-pairing._tcp  -> only shown while the phone's "Pair device with
  pairing code" screen is open. A PC that has never been paired needs
  `adb pair <ip>:<pairing port> <code>` before `adb connect` is accepted.
- The port is random and changes every time Wireless debugging is toggled, so
  it cannot be found by scanning a fixed port. mDNS is the way to find it.
- Passive: nothing is connected or changed by listing services.
- The phone must be awake and on the same network segment as the PC. Guest
  Wi-Fi or isolated mesh networks usually block multicast.


2. Emulators: MuMu (and similar), loopback only   [ports found, connect NOT yet tested]
---------------------------------------------------------------------------------------
Emulators do not advertise over mDNS, so they never appear in step 1.

On the development machine the MuMu VM process (MuMuVMMHeadless) was listening
on 127.0.0.1 ports 7555, 5559 and 16448. They are bound to loopback only, so:

- Only this PC can reach them; a scan of the LAN address (e.g. 192.168.178.185)
  will not find them, and other machines cannot connect.
- Probe 127.0.0.1 on the known emulator ports instead. 7555 is the traditional
  MuMu adb port; MuMu 12 uses 16384 + 32 * instance number (16448 = instance 2).
- Which of the open ports actually speaks adb has not been confirmed yet.
  Confirm with `adb connect 127.0.0.1:<port>`, or by sending the adb handshake.

Finding the ports without guessing (Windows):

    Get-Process | ? { $_.Name -match 'mumu|nemu' }
    Get-NetTCPConnection -State Listen | ? { $ids -contains $_.OwningProcess }


3. Legacy `adb tcpip 5555` devices: subnet port probe   [proposed, NOT run]
----------------------------------------------------------------------------
Devices switched to TCP mode with `adb tcpip 5555` do not advertise via mDNS.
To find them, try a plain TCP connect to each host of the local subnet
(192.168.178.0/24 here) on the adb ports (5555-5559, 7555, 16384, 16416,
16448) with a short timeout (~300 ms), then confirm hits with a real adb
handshake. Skip virtual adapters such as Hyper-V's "Default Switch"
(172.18.192.0/20).


Combined approach for the app
-----------------------------
1. mDNS            -> Wireless-debugging phones
2. Loopback probe  -> local emulators
3. Subnet probe    -> legacy tcpip devices (optional)

Merge the results into one list of ip:port entries, verify each with an adb
handshake, and only then offer them to the user to connect.


Tooling notes
-------------
- adb.exe used: C:\Program Files\Netease\MuMuPlayer\nx_device\15.0\shell\adb.exe
  (adb 1.0.41, version 36.0.0). A stock platform-tools adb also supports
  `mdns`.
- Scripts/connect-emulator.bat already exists, and hardcodes
  localhost:7555; the discovery above would replace that hardcoded port.
