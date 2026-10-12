using com.road.yishi.proto.army;
using com.road.yishi.proto.player;
using Game.Database.Templates;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.LoginLoadReq)]
public sealed class LoginLoadRequestHandler(
    BuildingCreator creator,
    GameRules rules,
    TimeProvider clock,
    LoginPackets packets,
    QuestPackets questPackets,
    ArmyPackets armyPackets,
    ItemPackets itemPackets,
    LeedPackets leedPackets,
    OuterCityLands lands,
    TemplateCatalog templates,
    ILogger<LoginLoadRequestHandler> logger) : PlayerPacketHandler<PlayerDataMsg>
{
    protected override async ValueTask HandleAsync(GameClient client, GamePlayer player, PlayerDataMsg message)
    {
        if (!player.LoginDataSent && message.Castle)
        {
            player.LoginDataSent = true;

            if (!rules.Gold.AccruesOffline.Value)
            {
                player.Castle.RestartGoldAccrual(clock.GetUtcNow().UtcDateTime);
            }

            await creator.CreateUnlockedByLevelAsync(player, client.ConnectionAborted);
            packets.SendInitData(player);
            _ = player.SendAsync(Opcode.CastleLands, OuterCityPackets.Lands(player, lands, templates, rules.OuterCity));

            if (message.Army)
            {
                _ = player.SendAsync(Opcode.ArmySerial, armyPackets.Serial(player));
                _ = player.SendAsync(Opcode.ArmyPawnUpdated, armyPackets.CastlePawns(player));
            }

            if (message.Bag)
            {
                foreach (var bag in itemPackets.Login(player))
                {
                    _ = player.SendAsync(Opcode.ItemMoved, bag);
                }
            }

            if (message.Leed)
            {
                _ = player.SendAsync(Opcode.LeedUpdated, leedPackets.All(player));
            }

            return;
        }

        if (player.LoginDataSent && !player.LoginStateSent && message.Quest)
        {
            player.LoginStateSent = true;
            _ = player.SendAsync(Opcode.QuestUpdated, questPackets.Updated(player, player.Quests.All));
            packets.SendLoginState(player);
            _ = player.SendAsync(Opcode.CampaignRank, CampaignPackets.Ranks(player, player.CampaignRanks.All));
            return;
        }

        logger.LogDebug("No login data to send for player {PlayerId} on this loginDataReq", player.PlayerId);
    }
}
