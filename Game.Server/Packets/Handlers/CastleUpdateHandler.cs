using Game.Database.Templates;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.CastleUpdateReq)]
public sealed class CastleUpdateHandler(TemplateCatalog templates, GameRules rules, TimeProvider clock) : PlayerPacketHandler<EmptyMessage>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        player.Castle.UpdateGold(templates, rules.Gold, player.Buildings, clock.GetUtcNow().UtcDateTime);

        _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(player.Castle));

        return ValueTask.CompletedTask;
    }
}
