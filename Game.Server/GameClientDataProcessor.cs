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
        // Only place the cast is needed: GameServer.GetNewClient always builds a GameClient, but
        // the base class is typed against BaseClient because Game.Network knows nothing of the game.
        if (client is not GameClient gameClient || !PacketHandlerRegistry.TryDispatch(gameClient, header, body))
        {
            base.HandlePacket(client, header, body);
        }
    }
}
