using System.Net;
using Game.Sniffer.Capture;
using Game.Sniffer.Core.Capture;
using Game.Sniffer.Core.Protocol;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateLogger();

var device = DeviceSelector.Choose();
var server = new IPEndPoint(ReadIPAddress(), ReadPort());
var saveToPath = BuildRecordingPath(server);

Console.WriteLine($"Recording to {saveToPath}");

var capture = new NetworkCapture(device, server, Log.Logger, saveToPath);

capture.PacketObserved += LogPacket;

var stopSignal = new ManualResetEventSlim();

Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    stopSignal.Set();
};

capture.Start();

Console.WriteLine("Sniffing, press Ctrl+C to stop.");

stopSignal.Wait();

capture.Stop();
Log.CloseAndFlush();

return 0;

static void LogPacket(ObservedPacket packet)
{
    var direction = packet.Direction == PacketDirection.ClientToServer ? "C->S" : "S->C";

    Log.Information(
        "[{Session}] {Direction} code {Code} ({Name}, {Length} bytes): {Body}",
        packet.SessionLabel,
        direction,
        packet.Code,
        packet.OpcodeName,
        packet.Length,
        PacketBodyFormatter.Format(packet.Code, packet.Body));
}

static IPAddress ReadIPAddress()
{
    while (true)
    {
        Console.Write("Server IP: ");

        var line = Console.ReadLine() ?? throw new InvalidOperationException("No input available for the server IP.");

        if (IPAddress.TryParse(line, out var address))
        {
            return address;
        }

        Console.WriteLine("Enter a valid IP address (e.g. 127.0.0.1).");
    }
}

static ushort ReadPort()
{
    while (true)
    {
        Console.Write("Server port: ");

        var line = Console.ReadLine() ?? throw new InvalidOperationException("No input available for the server port.");

        if (ushort.TryParse(line, out var port) && port > 0)
        {
            return port;
        }

        Console.WriteLine("Enter a valid TCP port (1-65535).");
    }
}

// One file per capture session (one run of the program), grouped by day - Records/<date>/<time
// the session started>_<server>.pcap. Anchored to the executable's own folder (not the process's
// current directory) so the layout is the same whether launched via `dotnet run`, a shortcut, or
// double-clicking the .exe - those start with different working directories otherwise.
static string BuildRecordingPath(IPEndPoint server)
{
    var now = DateTimeOffset.Now;
    var directory = Path.Combine(AppContext.BaseDirectory, "Records", now.ToString("yyyy-MM-dd"));
    var serverTag = $"{server.Address}_{server.Port}".Replace(':', '-');
    var fileName = $"{now:HH-mm-ss}_{serverTag}.pcap";

    return Path.Combine(directory, fileName);
}
