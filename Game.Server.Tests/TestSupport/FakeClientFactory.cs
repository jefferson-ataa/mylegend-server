using System.Net;
using System.Net.Sockets;
using Game.Network.Clients;
using Game.Network.Server;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests.TestSupport;

// Builds a BaseClient without opening a real connection: TcpListener/TcpClient constructors do not
// perform any I/O by themselves, and RemoteEndPoint on an unconnected socket is simply null.
internal static class FakeClientFactory
{
    internal static BaseClient Create()
    {
        var server = new BaseServer(IPAddress.Loopback, 0, maxConnectedClients: 1, transportBufferSize: 1024, NullLoggerFactory.Instance);
        var tcpClient = new TcpClient();
        var dataProcessor = new GameClientDataProcessor(NullLogger.Instance, 1024);

        return new BaseClient(server, tcpClient, 1024, NullLogger.Instance, dataProcessor);
    }
}
