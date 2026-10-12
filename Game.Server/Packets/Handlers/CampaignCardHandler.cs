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

[Packet(Opcode.CampaignCardTake)]
public sealed class CampaignCardHandler(
    TemplateCatalog templates,
    GameRules rules,
    ItemCreator itemCreator,
    ItemPackets itemPackets,
    Random random,
    ILogger<CampaignCardHandler> logger) : PlayerPacketHandler<CampaignReqMsg>
{
    private const string AnyJob = "0";
    private const int SystemChannel = 3;

    protected override async ValueTask HandleAsync(GameClient client, GamePlayer player, CampaignReqMsg message)
    {
        var campaign = player.Campaign;
        var index = message.ParaInt2;
        var info = templates.All<CampaignInfo>().FirstOrDefault(candidate => candidate.CampaignId == campaign.CampaignId);
        var job = templates.Get<GameHeroTempInfo>(player.Profile.Pic).Job.ToString(CultureInfo.InvariantCulture);
        var prizes = (info?.Item ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(id => int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var templateId) ? templates.Find<ItemTempInfo>(templateId) : null)
            .OfType<ItemTempInfo>()
            .Where(item => item.Job.Split(',').Any(itemJob => itemJob == AnyJob || itemJob == job))
            .ToList();

        if (index < 0 || index >= rules.Campaigns.CardCount.Value || prizes.Count == 0 || !campaign.TakeCard())
        {
            logger.LogWarning("Player {PlayerId} cannot take card {Index} of campaign {CampaignId}", player.PlayerId, index, campaign.CampaignId);
            return;
        }

        var prize = prizes[random.Next(prizes.Count)];

        if (await itemCreator.CreateInBagAsync(player, prize, 1, rules.Campaigns.CardsBound.Value, client.ConnectionAborted) is not { } item)
        {
            return;
        }

        var moved = new ItemMovedListMsg();
        moved.Moveds.Add(itemPackets.Moved(player.PlayerId, item, isNew: true));
        var items = rules.Items;

        _ = player.SendAsync(Opcode.ItemMoved, moved);
        _ = player.SendAsync(Opcode.CampaignCardTaken, new CampaignTakeCardsMsg
        {
            PlayerId = player.PlayerId,
            Name = player.Profile.NickName,
            Pay = false,
            Index = index,
            TemplateId = item.TemplateId,
            Count = item.Count,
            Bind = item.Bind,
            RandomSkill1 = item.RandomSkill1,
            RandomSkill2 = 0,
            RandomSkill3 = 0,
            RandomSkill4 = 0,
            RandomSkill5 = 0,
        });
        _ = player.SendAsync(Opcode.ChatChannel, new ChatChannelMsg
        {
            Channel = SystemChannel,
            EncodeMsg = string.Format(
                CultureInfo.InvariantCulture,
                items.ObtainedMessage.Value,
                string.Format(CultureInfo.InvariantCulture, items.ObtainedItemFormat.Value, prize.TemplateName, item.Count)),
        });

        logger.LogInformation("Player {PlayerId} took card {Index} of campaign {CampaignId}: item {TemplateId}", player.PlayerId, index, campaign.CampaignId, item.TemplateId);
    }
}
