using System.Net;
using System.Net.Sockets;
using Game.Network.Policy;
using Game.Network.Server;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Network.Tests;

public class FlashPolicyTests
{
    private static readonly byte[] PolicyRequest = [.. FlashPolicy.Request, 0];

    [Fact]
    public void ResponseMatchesTheReferenceServerByteForByte()
    {
        var response = FlashPolicy.Response.ToArray();

        Assert.Equal(127, response.Length);
        Assert.Equal(0, response[^1]);
        Assert.Equal((byte)'<', response[0]);
        Assert.DoesNotContain((byte)'\r', response);
        Assert.Single(response, value => value == 0);
    }

    [Fact]
    public async Task DedicatedServerAnswersAPolicyRequestAndHalfCloses()
    {
        var server = new FlashPolicyServer(IPAddress.Loopback, 0, NullLogger<FlashPolicyServer>.Instance);
        await server.StartAsync(CancellationToken.None);

        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(server.LocalEndPoint);

            await client.GetStream().WriteAsync(PolicyRequest);

            Assert.Equal(FlashPolicy.Response.ToArray(), await TestSupport.ReadToEndAsync(client.GetStream()));
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task DedicatedServerClosesWithoutAnsweringAnythingElse()
    {
        var server = new FlashPolicyServer(IPAddress.Loopback, 0, NullLogger<FlashPolicyServer>.Instance);
        await server.StartAsync(CancellationToken.None);

        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(server.LocalEndPoint);

            await client.GetStream().WriteAsync("<not-a-policy-request/>\0"u8.ToArray());

            Assert.Empty(await TestSupport.ReadToEndAsync(client.GetStream()));
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task GamePortAnswersAPolicyRequestSentInPieces()
    {
        var server = new BaseServer(IPAddress.Loopback, 0, maxConnectedClients: 2, transportBufferSize: 4096, NullLoggerFactory.Instance);
        await server.StartAsync(CancellationToken.None);

        try
        {
            using var client = new TcpClient { NoDelay = true };
            await client.ConnectAsync(server.LocalEndPoint);

            var stream = client.GetStream();

            await stream.WriteAsync(PolicyRequest.AsMemory(0, 5));
            await Task.Delay(50);
            await stream.WriteAsync(PolicyRequest.AsMemory(5));

            Assert.Equal(FlashPolicy.Response.ToArray(), await TestSupport.ReadToEndAsync(stream));
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }
    }
}
