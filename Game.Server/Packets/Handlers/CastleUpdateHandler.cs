using Game.Database.Templates;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.CastleUpdateReq)]
public sealed class CastleUpdateHandler(TemplateCatalog templates, GameRules rules, TimeProvider clock) : PacketHandler<EmptyMessage>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, EmptyMessage message)
    {
        if (client.Player is not { } player)
        {
            return ValueTask.CompletedTask;
        }

        player.Castle.UpdateGold(templates, rules.Gold, player.Buildings, clock.GetUtcNow().UtcDateTime);

        _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(player.Castle));

        return ValueTask.CompletedTask;
    }
}
