using Game.Network.Clients;
using Game.Network.Processing;
using Game.Network.Protocol;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Network;

public class GameClientDataProcessor(ILogger logger, int transportBufferSize, PacketHandlerRegistry registry)
    : ClientDataProcessor(logger, transportBufferSize)
{
    public UnhandledPacketLog Unhandled { get; } = new(logger);

    protected override async ValueTask HandlePacketAsync(BaseClient client, PacketHeader header, ReadOnlyMemory<byte> body)
    {
        if (client is not GameClient gameClient)
        {
            await base.HandlePacketAsync(client, header, body);
            return;
        }

        bool dispatched;
        var player = gameClient.Player;

        try
        {
            if (player is null)
            {
                dispatched = await registry.TryDispatchAsync(gameClient, header, body);
            }
            else
            {
                await player.Lock.WaitAsync(gameClient.ConnectionAborted);

                try
                {
                    if (!ReferenceEquals(player.Session, gameClient))
                    {
                        return;
                    }

                    dispatched = await registry.TryDispatchAsync(gameClient, header, body);
                }
                finally
                {
                    player.Lock.Release();
                }
            }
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
            Unhandled.Record(gameClient, header, body);
        }
    }
}
