using Game.Network.Protocol;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Players.Castle;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.CastleUpdateReq)]
public sealed class CastleUpdateHandler(CastleEconomy economy) : PacketHandler<EmptyMessage>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, EmptyMessage message)
    {
        if (client.Player is not { } player)
        {
            return ValueTask.CompletedTask;
        }

        var production = economy.Accrue(player);

        _ = player.SendAsync(Opcode.CastleUpdate, CastleEconomy.YieldMessage(player.Castle, production));

        return ValueTask.CompletedTask;
    }
}
