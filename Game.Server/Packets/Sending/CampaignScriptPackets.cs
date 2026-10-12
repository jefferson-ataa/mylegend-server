using com.road.yishi.proto.campaign;
using com.road.yishi.proto.gameplot;
using com.road.yishi.proto.player;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Sending;

public sealed class CampaignScriptPackets(
    CampaignNodes campaignNodes,
    CampaignPackets campaignPackets,
    GameRules rules,
    ArmyPackets armyPackets,
    BattlePackets battlePackets,
    TemplateCatalog templates,
    ILogger<CampaignScriptPackets> logger)
{
    private const string CampaignScene = "CAMPAIGN_MAP_SCENE";
    private const string FlickerMovie = "FLICKER";

    public void Send(GamePlayer player, CampaignScripts.Node node, IEnumerable<CampaignScripts.ScriptAction> actions)
    {
        foreach (var action in actions)
        {
            Send(player, node, action);
        }
    }

    public void OpenNode(GamePlayer player, int campDataId, int state)
    {
        var mapId = player.Campaign.MapId;
        var node = campaignNodes.Of(mapId).FirstOrDefault(candidate => candidate.CampDataId == campDataId);

        _ = player.SendAsync(Opcode.CampaignNodeUpdate, new CampaignNodeUpdateMsg
        {
            NodeId = node?.NodeId ?? campDataId,
            NodeState = state,
            UuId = Guid.NewGuid().ToString(),
            Param1 = 0,
            sonType = node?.SonType ?? 0,
        });
    }

    public void Send(GamePlayer player, CampaignScripts.Node node, CampaignScripts.ScriptAction action)
    {
        var campaign = player.Campaign;

        switch (action.Type)
        {
            case CampaignActionType.Plot:
                _ = player.SendAsync(Opcode.Plot, Plot(player, action));
                break;

            case CampaignActionType.Camera:
                _ = player.SendAsync(Opcode.MoveCamera, new PlayerMoveCameraMsg { Scene = CampaignScene, TargetX = action.X, TargetY = action.Y });
                break;

            case CampaignActionType.Flicker:
                _ = player.SendAsync(Opcode.PlayerMovie, new PlayerMovieMsg
                {
                    MovieTargetType = 0,
                    TargetId = NodeId(campaign.MapId, action.CampDataId),
                    MovieType = FlickerMovie,
                    Delay = action.Delay,
                });
                break;

            case CampaignActionType.Teleport:
                campaign.MoveTo(action.X, action.Y);
                _ = player.SendAsync(Opcode.PlayerMove, new PlayerMoveMsg
                {
                    UserId = player.PlayerId,
                    MapId = campaign.MapId,
                    TarX = action.X,
                    TarY = action.Y,
                    IsmoveCamera = action.Flag != 0,
                });
                break;

            case CampaignActionType.NodeState:
                _ = player.SendAsync(Opcode.CampaignNodeUpdate, new CampaignNodeUpdateMsg
                {
                    NodeId = NodeId(campaign.MapId, action.CampDataId),
                    NodeState = action.State,
                    Param1 = 0,
                });
                break;

            case CampaignActionType.Follow:
                var escortId = NodeId(campaign.MapId, action.CampDataId);
                _ = player.SendAsync(Opcode.NpcFollow, new NPCFollowMsg { EscortId = escortId, FollowId = player.PlayerId, curposX = campaign.PosX, curposY = campaign.PosY });
                _ = player.SendAsync(Opcode.NpcMove, new NPCMoveMsg { Id = escortId, CurPosX = campaign.PosX, CurPosY = campaign.PosY });
                break;

            case CampaignActionType.Battle:
                var fight = player.Battle.Start(campaign.MapId, node.CampDataId, action, node.OnVictory);
                _ = player.SendAsync(Opcode.MapUpdated, armyPackets.Updated(player, (int)ArmyState.Fighting));
                _ = player.SendAsync(Opcode.CampaignNodeUpdate, new CampaignNodeUpdateMsg
                {
                    NodeId = NodeId(campaign.MapId, node.CampDataId),
                    NodeState = (int)CampaignNodeState.Fighting,
                    UserId = player.PlayerId,
                    Param1 = 0,
                });
                _ = player.SendAsync(Opcode.CampaignArmy, ArmyPackets.CampaignPosition(player, (int)ArmyState.Fighting));
                _ = player.SendAsync(Opcode.BattlePrepare, battlePackets.Prepare(player, fight));
                break;

            case CampaignActionType.ChangeMap:
                ChangeMap(player, node, action);
                break;

            case CampaignActionType.Finish:
                var campaignId = campaign.CampaignId;
                campaign.Leave();
                _ = player.SendAsync(Opcode.CampaignBuffer, new CampaignBufferMsg { ArmyId = player.PlayerId });
                _ = player.SendAsync(Opcode.ArmySerial, armyPackets.Serial(player));
                _ = player.SendAsync(Opcode.ArmySerial, armyPackets.Serial(player));
                _ = player.SendAsync(Opcode.MapUpdated, armyPackets.Updated(player, (int)ArmyState.Idle));
                player.OnCampaignCompleted(campaignId);
                _ = player.SendAsync(Opcode.CampaignFinish, new EmptyMessage());
                break;

            default:
                logger.LogInformation(
                    "Player {PlayerId} reached a {Action} step on campaign map {MapId}, which the server does not run yet",
                    player.PlayerId,
                    action.Type,
                    campaign.MapId);
                break;
        }
    }

    private void ChangeMap(GamePlayer player, CampaignScripts.Node node, CampaignScripts.ScriptAction action)
    {
        var training = rules.TrainingCampaign;
        var campaign = player.Campaign;
        var (createdType, posX, posY) = action.MapId == training.SecondMapId.Value
            ? (training.SecondMapRoomCreatedType.Value, training.SecondMapStartX.Value, training.SecondMapStartY.Value)
            : (training.FirstMapRoomCreatedType.Value, training.FirstMapStartX.Value, training.FirstMapStartY.Value);

        _ = player.SendAsync(Opcode.PlayerNodeState, new PlayerNodeStateMsg
        {
            MapId = campaign.MapId,
            NodeId = node.CampDataId,
            IsStand = true,
            ArmyId = player.PlayerId,
        });

        campaign.Enter(action.MapId, posX, posY);

        _ = player.SendAsync(Opcode.RoomCreated, CampaignPackets.RoomCreated(createdType, action.MapId));
        _ = player.SendAsync(Opcode.CampaignNodeList, campaignPackets.NodeList(action.MapId));
        _ = player.SendAsync(Opcode.CampaignFog, CampaignPackets.Fog(templates.Get<MapInfo>(action.MapId), rules.Campaigns.FogCellHeight.Value));

        if (action.CampDataId != 0)
        {
            _ = player.SendAsync(Opcode.NpcFollow, new NPCFollowMsg
            {
                EscortId = NodeId(action.MapId, action.CampDataId),
                FollowId = player.PlayerId,
                curposX = action.X,
                curposY = action.Y,
            });
        }

        _ = player.SendAsync(Opcode.RoomEnter, CampaignPackets.RoomEnter(player, action.MapId, posX, posY, armyPackets.Arm(player), armyPackets.Cloth(player)));
        _ = player.SendAsync(Opcode.CampaignArmy, ArmyPackets.CampaignPosition(player, (int)ArmyState.Idle));
    }

    private static PlotMsg Plot(GamePlayer player, CampaignScripts.ScriptAction action)
    {
        var profile = player.Profile;
        var plot = new PlotMsg { Loop = false, SceneType = action.SceneType };

        plot.Infoes.AddRange((action.Lines ?? []).Select(line => new PlotInfoMsg
        {
            Index = line.Index,
            Direction = line.Direction,
            RoleId = line.Player ? profile.Pic : line.RoleId,
            RoleName = line.RoleName == CampaignScripts.PlayerName ? profile.NickName : line.RoleName,
            Event = line.Event,
            Param = line.Param,
            Text = line.Text,
        }));

        return plot;
    }

    private int NodeId(int mapId, int campDataId) =>
        campaignNodes.Of(mapId).FirstOrDefault(node => node.CampDataId == campDataId)?.NodeId ?? campDataId;
}
