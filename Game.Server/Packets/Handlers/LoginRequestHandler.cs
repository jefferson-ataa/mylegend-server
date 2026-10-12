using com.road.yishi.proto.player;
using Game.Database.Users;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.Infrastructure;
using Game.Server.Logic.Creation;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Game.Server.World;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.LoginGateway)]
public sealed class LoginRequestHandler(
    UserDbContext database,
    TimeProvider clock,
    WorldManager world,
    PlayerCreator creator,
    GameRules rules,
    LoginPackets packets,
    ILogger<LoginRequestHandler> logger) : PacketHandler<LoginReqMsg>
{
    public override async ValueTask HandleAsync(GameClient client, PacketHeader header, LoginReqMsg message)
    {
        if (!LoginKeyExchangeHandler.TryApply(client, message))
        {
            logger.LogWarning(
                "Dropping client {ClientId}: LoginReqMsg carries invalid ekeys [{Ekeys}]",
                client.Id,
                string.Join(',', message.Ekeys ?? []));

            client.Disconnect();
            return;
        }

        var playerId = header.ClientId;

        if (!await ConsumeLoginSessionAsync(database, playerId, message.Key, clock.GetUtcNow().UtcDateTime, client.ConnectionAborted))
        {
            logger.LogWarning("Dropping client {ClientId}: player {PlayerId} failed authentication", client.Id, playerId);

            client.Disconnect();
            return;
        }

        await creator.CompleteAsync(playerId, rules.NewAccountKit, client.ConnectionAborted);

        if (await world.LoginAsync(playerId, client, client.ConnectionAborted) is not { } player)
        {
            logger.LogWarning("Dropping client {ClientId}: player {PlayerId} could not be loaded", client.Id, playerId);

            client.Disconnect();
            return;
        }

        client.Player = player;

        var campaigns = rules.Campaigns;
        player.Profile.RechargeWeary(clock.GetLocalNow().DateTime, campaigns.WearyRechargeHour.Value, campaigns.WearyDailyRecharge.Value, campaigns.WearyMax.Value);

        player.OnLoggedIn();
        _ = player.SendAsync(Opcode.PlayerInfo, packets.PlayerInfo(player));

        logger.LogInformation(
            "Player {PlayerId} '{NickName}' logged in from client {ClientId}",
            playerId,
            player.Profile.NickName,
            client.Id);
    }

    internal static async Task<bool> ConsumeLoginSessionAsync(
        UserDbContext database,
        int playerId,
        string? key,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        if (playerId <= 0 || key is not { Length: 32 } || !key.All(char.IsAsciiHexDigit))
        {
            return false;
        }

        var keyHash = key.ToLowerInvariant();

        var consumed = await database.LoginSessions
            .Where(session => session.PlayerId == playerId && session.KeyHash == keyHash && session.ExpiresAt > utcNow && session.Player.NickName != "")
            .ExecuteDeleteAsync(cancellationToken);

        return consumed == 1;
    }
}
