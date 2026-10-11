using com.road.yishi.proto.novice;
using Game.Database.Templates;
using Game.Database.Templates.Newbie;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.PlayerNovice)]
public sealed class NoviceProcessHandler(
    TemplateCatalog templates,
    GameRules rules,
    ILogger<NoviceProcessHandler> logger) : PacketHandler<NoviceReqMsgMsg>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, NoviceReqMsgMsg message)
    {
        if (client.Player is not { } player)
        {
            return ValueTask.CompletedTask;
        }

        var current = player.Profile.NoviceProcess;
        var saved = message.NoviceProcess;

        if (templates.Find<NewbieNode>(saved) is null)
        {
            logger.LogWarning("Player {PlayerId} saved tutorial step {NoviceProcess}, which is not a newbie node", player.PlayerId, saved);
            return ValueTask.CompletedTask;
        }

        if (rules.Tutorial.NoviceProcessOnlyForward.Value && saved <= current)
        {
            logger.LogWarning("Player {PlayerId} saved tutorial step {NoviceProcess} behind the stored {Current}", player.PlayerId, saved, current);
            return ValueTask.CompletedTask;
        }

        player.Profile.SetNoviceProcess(saved);

        logger.LogInformation("Player {PlayerId} reached tutorial step {NoviceProcess}", player.PlayerId, saved);

        return ValueTask.CompletedTask;
    }
}
