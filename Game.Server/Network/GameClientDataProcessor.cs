using Game.Network.Clients;
using Game.Network.Processing;
using Game.Network.Protocol;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Network;

public class GameClientDataProcessor(ILogger logger, int transportBufferSize, PacketHandlerRegistry registry)
    : ClientDataProcessor(logger, transportBufferSize)
{
    protected override async ValueTask HandlePacketAsync(BaseClient client, PacketHeader header, ReadOnlyMemory<byte> body)
    {
        if (client is not GameClient gameClient)
        {
            await base.HandlePacketAsync(client, header, body);
            return;
        }

        bool dispatched;

        try
        {
            dispatched = await registry.TryDispatchAsync(gameClient, header, body);
        }
        catch (OperationCanceledException) when (gameClient.ConnectionAborted.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            Logger.LogError(
                ex,
                "Handler for code {Code} failed for client {ClientId} (player {PlayerId}); body: {Payload}",
                header.Code,
                gameClient.Id,
                gameClient.Player?.PlayerId,
                Convert.ToHexString(body.Span));

            return;
        }

        if (!dispatched)
        {
            await base.HandlePacketAsync(client, header, body);
        }
    }
}
