# [Android] Setting up Shizuku

Main page > **Shizuku**

The Azur Lane Mod Manager Android app needs [Shizuku](https://github.com/RikkaApps/Shizuku/releases), a separate free app, to install mods into Azur Lane.

The Azur Lane Mod Manager app guides you through the setup, one step at a time.<br>
[Getting started](../../getting-started.md#set-up-the-phone-or-emulator) explains these steps, and what Shizuku's access is used for.

*Setup showing that Shizuku is not running:*<br>
<img src="../../Resources/Images/android-shizuku-not-running.png" alt="Shizuku setup showing Shizuku not running, with Open Shizuku" width="640">

*Setup showing that Shizuku is ready:*<br>
<img src="../../Resources/Images/android-shizuku-ready.png" alt="Shizuku setup showing Shizuku ready" width="640">

## Starting Shizuku

Open Shizuku and choose how to start it.

*Shizuku when it is not running:*<br>
<img src="../../Resources/Images/android-shizuku-app.png" alt="Shizuku with its three ways to start" width="640">

### With root

On a rooted phone or emulator, tap **Start** under **Start (for rooted devices)**.

### Without root

Connect to Wi-Fi to start Shizuku.<br>
Shizuku starts using wireless debugging, which Android only allows on Wi-Fi.

Pairing is only needed once:

1. In Android's settings, turn on **Developer options**, then **USB debugging** and **Wireless debugging** inside them.
2. In Shizuku, tap **Pairing** under **Start via Wireless debugging**.<br>
   Allow Shizuku's notifications when it asks: the pairing code is entered in one.
3. On Android's **Wireless debugging** page, tap **Pair device with pairing code**.
4. In Shizuku's notification, tap **Enter pairing code**, enter the code and tap **Send**.
5. In Shizuku, tap **Start** under **Start via Wireless debugging**.
6. Go back to Azur Lane Mod Manager, tap **Allow**, then **Allow all the time**.

Names of Android's settings can differ per phone or emulator.<br>
Shizuku's own [step-by-step guide](https://shizuku.rikka.app/guide/setup/) explains this in more detail.

## After restarting your phone or emulator

Without root, Shizuku has to be started again after each restart.<br>
Installed mods stay in Azur Lane.
