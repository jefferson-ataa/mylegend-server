using SharpPcap;

namespace Game.Sniffer.Capture;

// Interactive picker over the network adapters Npcap exposes - includes the special loopback
// adapter Npcap creates when installed with "Support loopback traffic", which is what makes the
// same-machine (client and Game.Server both on 127.0.0.1) scenario capturable at all.
public static class DeviceSelector
{
    public static ICaptureDevice Choose()
    {
        var devices = CaptureDeviceList.Instance;

        if (devices.Count == 0)
        {
            throw new InvalidOperationException(
                "No capture devices found. Is Npcap installed (https://npcap.com/)? Is Game.Sniffer running as Administrator?");
        }

        Console.WriteLine("Available network adapters:");

        for (var i = 0; i < devices.Count; i++)
        {
            Console.WriteLine($"  [{i}] {devices[i].Description}");
        }

        while (true)
        {
            Console.Write("Choose an adapter number: ");

            var line = Console.ReadLine();

            if (line is null)
            {
                // Stdin closed (EOF) - there is no terminal to keep prompting.
                throw new InvalidOperationException("No input available to choose an adapter.");
            }

            if (int.TryParse(line, out var index) && index >= 0 && index < devices.Count)
            {
                return devices[index];
            }

            Console.WriteLine($"Enter a number between 0 and {devices.Count - 1}.");
        }
    }
}
