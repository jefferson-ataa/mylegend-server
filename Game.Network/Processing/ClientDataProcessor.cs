using Game.Network.Clients;
using Microsoft.Extensions.Logging;

namespace Game.Network.Processing;

public class ClientDataProcessor(ILogger logger)
{
    public virtual void Process(BaseClient client, ReadOnlySpan<byte> data) =>
        logger.LogInformation(
            "Received {ByteCount} bytes from client {ClientId} at {RemoteEndPoint}: {Payload}",
            data.Length,
            client.Id,
            client.RemoteEndPoint,
            Convert.ToHexString(data));
}
