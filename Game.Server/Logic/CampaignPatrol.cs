using com.road.yishi.proto.campaign;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Microsoft.Extensions.Logging;

namespace Game.Server.Logic;

public sealed class CampaignPatrol(
    CampaignScripts scripts,
    CampaignNodes nodes,
    GameRules rules,
    TimeProvider clock,
    ILogger<CampaignPatrol> logger)
{
    public void Start(GamePlayer player)
    {
        var mapId = player.Campaign.MapId;

        if (!scripts.Of(mapId).Any(node => node.Patrol is { Count: > 0 }))
        {
            return;
        }

        _ = PatrolAsync(player, mapId, player.Campaign.StartPatrol());
    }

    internal void Tick(GamePlayer player, int mapId)
    {
        var campaign = player.Campaign;
        var fighting = player.Battle.Current?.CampDataId;

        foreach (var node in scripts.Of(mapId).Where(node => node.Patrol is { Count: > 0 }).OrderBy(node => node.CampDataId))
        {
            if (campaign.IsDestroyed(node.CampDataId) || node.CampDataId == fighting
                || nodes.Of(mapId).FirstOrDefault(candidate => candidate.CampDataId == node.CampDataId) is not { } info)
            {
                continue;
            }

            var point = campaign.NextPatrolPoint(node.CampDataId, node.Patrol!);
            _ = player.SendAsync(Opcode.NpcMove, new NPCMoveMsg { Id = info.NodeId, CurPosX = point.X, CurPosY = point.Y });
        }
    }

    private async Task PatrolAsync(GamePlayer player, int mapId, CancellationToken stopped)
    {
        var interval = TimeSpan.FromSeconds(rules.Campaigns.PatrolIntervalSeconds.Value);

        try
        {
            while (true)
            {
                await Task.Delay(interval, clock, stopped);
                await player.Lock.WaitAsync(stopped);

                try
                {
                    if (player.Session is null || !player.Campaign.IsOn(mapId))
                    {
                        return;
                    }

                    Tick(player, mapId);
                }
                finally
                {
                    player.Lock.Release();
                }
            }
        }
        catch (OperationCanceledException) when (stopped.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "The patrol of campaign map {MapId} stopped for player {PlayerId}", mapId, player.PlayerId);
        }
    }
}
