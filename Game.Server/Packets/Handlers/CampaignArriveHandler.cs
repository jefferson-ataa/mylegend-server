using System.Globalization;
using com.road.yishi.proto.campaign;
using com.road.yishi.proto.chat;
using com.road.yishi.proto.item;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.CampaignArrive)]
public sealed class CampaignArriveHandler(
    CampaignScripts scripts,
    CampaignNodes nodes,
    CampaignScriptPackets scriptPackets,
    ItemCreator itemCreator,
    ItemPackets itemPackets,
    TemplateCatalog templates,
    GameRules rules,
    TimeProvider clock,
    ILogger<CampaignArriveHandler> logger) : PlayerPacketHandler<CampaignReqMsg>
{
    private const int NoticeChannel = 7;
    private const int SystemChannel = 3;
    private const int GoldNotifyId = 2;
    private const int GoldNotifyMapId = 1;
    private const string CampaignScene = "CAMPAIGN_MAP_SCENE";
    private const char WeaponSeparator = '|';

    protected override async ValueTask HandleAsync(GameClient client, GamePlayer player, CampaignReqMsg message)
    {
        var campaign = player.Campaign;

        if (scripts.Find(campaign.MapId, message.ParaInt1) is not { } node)
        {
            logger.LogDebug(
                "Player {PlayerId} arrived at node {CampDataId}, which has no script on campaign map {MapId}",
                player.PlayerId,
                message.ParaInt1,
                campaign.MapId);

            return;
        }

        if (campaign.TakeStep(node, CampaignTrigger.Arrive) is not { } step)
        {
            return;
        }

        foreach (var action in step.Actions)
        {
            if (action.Type == CampaignActionType.Weapon)
            {
                await GiveWeaponAsync(client, player, node);
            }
            else if (action.Type == CampaignActionType.Gold)
            {
                GiveGold(player, node);
            }
            else
            {
                scriptPackets.Send(player, node, action);
            }
        }
    }

    private void GiveGold(GamePlayer player, CampaignScripts.Node node)
    {
        var bag = nodes.Of(node.MapId).First(candidate => candidate.CampDataId == node.CampDataId);
        var castle = player.Castle;

        if (player.Campaign.WithoutGains)
        {
            _ = player.SendAsync(Opcode.CampaignNodeUpdate, new CampaignNodeUpdateMsg
            {
                NodeId = bag.NodeId,
                NodeState = (int)CampaignNodeState.Destroyed,
                Param1 = 0,
            });

            return;
        }

        castle.UpdateGold(templates, rules.Gold, player.Buildings, clock.GetUtcNow().UtcDateTime);
        castle.Earn(bag.Param1, 0, rules.Campaigns.GoldCappedByMax.Value);

        var items = rules.Items;
        var obtained = string.Format(
            CultureInfo.InvariantCulture,
            items.ObtainedMessage.Value,
            string.Format(CultureInfo.InvariantCulture, items.ObtainedGoldFormat.Value, bag.Param1.ToString("#,0", CultureInfo.InvariantCulture)));

        _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(player));
        _ = player.SendAsync(Opcode.CampaignNotify, new CampaignNotifyMsg
        {
            Id = GoldNotifyId,
            Scene = CampaignScene,
            MapId = GoldNotifyMapId,
            Body = obtained,
            Delay = 0,
        });
        _ = player.SendAsync(Opcode.CampaignNodeUpdate, new CampaignNodeUpdateMsg
        {
            NodeId = bag.NodeId,
            NodeState = (int)CampaignNodeState.Destroyed,
            Param1 = bag.Param1,
        });
        _ = player.SendAsync(Opcode.ChatChannel, new ChatChannelMsg { Channel = SystemChannel, EncodeMsg = obtained });

        logger.LogInformation("Player {PlayerId} took {Gold} gold from node {CampDataId}", player.PlayerId, bag.Param1, node.CampDataId);
    }

    private async Task GiveWeaponAsync(GameClient client, GamePlayer player, CampaignScripts.Node node)
    {
        var weapons = nodes.Of(node.MapId).First(candidate => candidate.CampDataId == node.CampDataId).Param3.Split(WeaponSeparator);
        var job = player.Profile.Job;

        if (job < 1
            || job > weapons.Length
            || !int.TryParse(weapons[job - 1], NumberStyles.None, CultureInfo.InvariantCulture, out var templateId)
            || templates.Find<ItemTempInfo>(templateId) is not { } template)
        {
            logger.LogWarning("Node {CampDataId} has no weapon for job {Job}", node.CampDataId, job);

            return;
        }

        if (await itemCreator.CreateInBagAsync(player, template, 1, rules.Items.CollectedItemsBound.Value, client.ConnectionAborted) is not { } item)
        {
            return;
        }

        var moved = new ItemMovedListMsg();
        moved.Moveds.Add(itemPackets.Moved(player.PlayerId, item, isNew: true));

        _ = player.SendAsync(Opcode.ItemMoved, moved);
        _ = player.SendAsync(Opcode.ChatNotice, new ChatChannelMsg
        {
            Channel = NoticeChannel,
            EncodeMsg = string.Format(CultureInfo.InvariantCulture, rules.Items.CollectedMessage.Value, template.TemplateName),
        });
    }
}
