using Game.Network.Clients;
using Game.Network.Processing;
using Game.Network.Protocol;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server;

public class GameClientDataProcessor(ILogger logger, int transportBufferSize)
    : ClientDataProcessor(logger, transportBufferSize)
{
    protected override void HandlePacket(BaseClient client, in PacketHeader header, ReadOnlySpan<byte> body)
    {
        if (!PacketHandlerRegistry.TryDispatch(client, header.Code, body))
        {
            base.HandlePacket(client, header, body);
        }
    }
}
