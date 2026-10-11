using System.Net;
using System.Net.Sockets;
using Game.Network.Clients;
using Game.Network.Processing;
using Game.Network.Protocol;
using Game.Network.Server;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Network.Tests;

public class ConnectionLifecycleTests
{
    private const int TransportBufferSize = 4096;

    [Fact]
    public async Task AnExceptionWhileProcessingClosesTheConnection()
    {
        var server = new ThrowingServer();
        await server.StartAsync(CancellationToken.None);

        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(server.LocalEndPoint);

            await client.GetStream().WriteAsync(TestSupport.EncryptPacket(new StreamCipher(), 42, [1, 2, 3]));

            Assert.Empty(await TestSupport.ReadToEndAsync(client.GetStream()));
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task StopDisconnectsEveryConnectedClient()
    {
        var server = new BaseServer(IPAddress.Loopback, 0, maxConnectedClients: 4, TransportBufferSize, NullLoggerFactory.Instance);
        await server.StartAsync(CancellationToken.None);

        using var first = new TcpClient();
        using var second = new TcpClient();
        await first.ConnectAsync(server.LocalEndPoint);
        await second.ConnectAsync(server.LocalEndPoint);

        await Task.Delay(100);

        using var timeout = new CancellationTokenSource(TestSupport.Timeout);
        await server.StopAsync(timeout.Token);

        Assert.Empty(await TestSupport.ReadToEndAsync(first.GetStream()));
        Assert.Empty(await TestSupport.ReadToEndAsync(second.GetStream()));
    }

    [Fact]
    public async Task SendAsyncAfterDisconnectIsCancelledInsteadOfThrowing()
    {
        var client = new BaseClient(
            new BaseServer(IPAddress.Loopback, 0, 1, TransportBufferSize, NullLoggerFactory.Instance),
            new TcpClient(),
            TransportBufferSize,
            NullLogger.Instance,
            new ClientDataProcessor(NullLogger.Instance, TransportBufferSize));

        client.Disconnect();

        var send = client.SendAsync(1, [1, 2, 3]);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => send);
        Assert.False(client.IsConnected);
    }

    private sealed class ThrowingServer()
        : BaseServer(IPAddress.Loopback, 0, maxConnectedClients: 1, ConnectionLifecycleTests.TransportBufferSize, NullLoggerFactory.Instance)
    {
        protected override ClientDataProcessor GetNewDataProcessor() => new ThrowingProcessor();
    }

    private sealed class ThrowingProcessor() : ClientDataProcessor(NullLogger.Instance, TransportBufferSize)
    {
        protected override ValueTask HandlePacketAsync(BaseClient client, PacketHeader header, ReadOnlyMemory<byte> body) =>
            throw new InvalidOperationException("Handler failure on purpose");
    }
}
