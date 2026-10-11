using Game.Server.Network;
using System.Net;
using System.Net.Sockets;
using Game.Network.Server;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests.TestSupport;

internal static class FakeClientFactory
{
    internal static GameClient Create() => Create(new TcpClient());

    internal static GameClient Create(TcpClient tcpClient)
    {
        var server = new BaseServer(IPAddress.Loopback, 0, maxConnectedClients: 1, transportBufferSize: 1024, NullLoggerFactory.Instance);
        var dataProcessor = new GameClientDataProcessor(NullLogger.Instance, 1024, TestServices.CreateRegistry());

        return new GameClient(server, tcpClient, 1024, NullLogger.Instance, dataProcessor);
    }
}
