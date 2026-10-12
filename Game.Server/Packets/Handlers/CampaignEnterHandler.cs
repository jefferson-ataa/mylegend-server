using System.Globalization;
using com.road.yishi.proto.campaign;
using com.road.yishi.proto.chat;
using com.road.yishi.proto.player;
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

[Packet(Opcode.CampaignEnter)]
public sealed class CampaignEnterHandler(
    TemplateCatalog templates,
    GameRules rules,
    CampaignNodes nodes,
    CampaignScripts scripts,
    CampaignPackets campaignPackets,
    CampaignScriptPackets scriptPackets,
    ArmyPackets armyPackets,
    LoginPackets loginPackets,
    CampaignPatrol patrol,
    TimeProvider clock,
    ILogger<CampaignEnterHandler> logger) : PlayerPacketHandler<CampaignReqMsg>
{
    private const int StartNodeMasterType = 40;
    private const int FogCellWidth = 110;
    private const int MapNameMovieTarget = 3;
    private const string MapNameMovie = "MOVIE_MAP_NAME";
    private const int SystemChannel = 3;

    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, CampaignReqMsg message)
    {
        var campaignId = message.ParaInt2;
        var profile = player.Profile;
        var cost = rules.Campaigns.WearyCost.Value;
        var campaign = templates.All<CampaignInfo>().FirstOrDefault(candidate => candidate.CampaignId == campaignId);
        var map = templates.All<MapInfo>().Where(candidate => candidate.CampaignId == campaignId).OrderBy(candidate => candidate.Index).FirstOrDefault();
        var start = map is null ? null : nodes.Of(map.Id).FirstOrDefault(node => node.MasterType == StartNodeMasterType);

        if (player.Campaign.MapId != 0
            || campaign is null
            || map is null
            || map.CampaignId == templates.Get<MapInfo>(rules.TrainingCampaign.FirstMapId.Value).CampaignId
            || start is null
            || profile.Grades < campaign.MinLevel
            || profile.Weary < cost)
        {
            logger.LogWarning(
                "Player {PlayerId} cannot enter campaign {CampaignId} (level {Grades}, energy {Weary})",
                player.PlayerId,
                campaignId,
                profile.Grades,
                profile.Weary);

            return ValueTask.CompletedTask;
        }

        profile.SpendWeary(cost);
        player.Campaign.Enter(map.Id, start.PosX, start.PosY, campaignId, clock.GetUtcNow());

        _ = player.SendAsync(Opcode.RoomCreated, CampaignPackets.RoomCreated(rules.Campaigns.RoomCreatedType.Value, map.Id));
        _ = player.SendAsync(Opcode.MapUpdated, armyPackets.Updated(player, (int)ArmyState.Idle));
        _ = player.SendAsync(Opcode.RoomEnter, CampaignPackets.RoomEnter(player, map.Id, start.PosX, start.PosY, armyPackets.Arm(player), armyPackets.Cloth(player)));
        _ = player.SendAsync(Opcode.CampaignNodeList, campaignPackets.NodeList(map.Id));
        _ = player.SendAsync(Opcode.CampaignFog, CampaignPackets.Fog(
            map.Id,
            (int)Math.Ceiling(map.Height / (double)rules.Campaigns.FogCellHeight.Value),
            (int)Math.Ceiling(map.Width / (double)FogCellWidth)));
        _ = player.SendAsync(Opcode.PlayerMovie, new PlayerMovieMsg { MovieTargetType = MapNameMovieTarget, TargetId = 0, MovieType = MapNameMovie, Delay = 0 });

        if (scripts.Find(map.Id, start.CampDataId) is { } script && player.Campaign.TakeStep(script, CampaignTrigger.Enter) is { } step)
        {
            scriptPackets.Send(player, script, step.Actions);
        }

        patrol.Start(player);

        _ = player.SendAsync(Opcode.PlayerInfo, loginPackets.PlayerInfo(player));
        _ = player.SendAsync(Opcode.ChatChannel, new ChatChannelMsg
        {
            Channel = SystemChannel,
            EncodeMsg = string.Format(CultureInfo.InvariantCulture, rules.Campaigns.EnteredMessage.Value, campaign.CampaignName, cost),
        });

        logger.LogInformation(
            "Player {PlayerId} entered campaign {CampaignId} on map {MapId} for {Cost} energy, {Weary} left",
            player.PlayerId,
            campaignId,
            map.Id,
            cost,
            profile.Weary);

        return ValueTask.CompletedTask;
    }
}
