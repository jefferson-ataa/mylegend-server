using com.road.yishi.proto.lucky;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;

namespace Game.Server.Packets.Sending;

public sealed class AlchemyPackets(GameRules rules, TimeProvider clock)
{
    public PlayerLuckyMsg Refreshed(GamePlayer player, int gold)
    {
        var alchemy = rules.Alchemy;
        var done = player.Profile.AlchemiesToday(clock.GetLocalNow().DateTime, alchemy.ResetHour.Value);

        return new PlayerLuckyMsg
        {
            luckyCount = done,
            remainCount = Math.Max(0, alchemy.DailyCount.Value - done),
            Gold = gold,
        };
    }
}
