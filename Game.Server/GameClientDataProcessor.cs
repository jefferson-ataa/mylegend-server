using Game.Network.Clients;
using Game.Network.Processing;
using Game.Network.Protocol;
using Microsoft.Extensions.Logging;

namespace Game.Server;

public class GameClientDataProcessor(ILogger logger, int transportBufferSize)
    : ClientDataProcessor(logger, transportBufferSize)
{
    protected override void HandlePacket(BaseClient client, in PacketHeader header, ReadOnlySpan<byte> body) =>
        base.HandlePacket(client, header, body);
}
