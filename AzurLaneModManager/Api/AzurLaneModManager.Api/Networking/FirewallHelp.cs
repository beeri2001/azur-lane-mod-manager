namespace AzurLaneModManager.Api.Networking;

/// <summary>
/// The firewall commands that let the phone reach the Api. The Api never changes the firewall by itself: it only
/// prints the commands for the user to run (they need administrator rights).
/// </summary>
public static class FirewallHelp
{
    private const int MdnsPort = 5353;

    public static IReadOnlyList<string> Describe(int port)
    {
        if (OperatingSystem.IsWindows())
        {
            return
            [
                "Windows normally asks whether to allow the Api through the firewall the first time it runs: choose \"Private networks\".",
                "If that did not happen, or the phone still cannot connect, run this once in an administrator terminal:",
                $"  netsh advfirewall firewall add rule name=\"Azur Lane Mod Manager\" dir=in action=allow protocol=TCP localport={port} profile=private",
                "Also check that the network is set to \"Private\" and not \"Public\" (Settings > Network & internet)."
            ];
        }

        if (OperatingSystem.IsLinux())
        {
            return
            [
                "If a firewall is active, allow the Api's port and mDNS. With ufw:",
                $"  sudo ufw allow {port}/tcp",
                $"  sudo ufw allow {MdnsPort}/udp",
                "With firewalld:",
                $"  sudo firewall-cmd --permanent --add-port={port}/tcp --add-service=mdns && sudo firewall-cmd --reload"
            ];
        }

        return [$"Allow incoming TCP connections on port {port} and UDP port {MdnsPort} (mDNS) in your firewall."];
    }
}
