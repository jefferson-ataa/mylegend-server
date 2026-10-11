using com.road.yishi.proto.castle;
using Game.Server.GameObjects;

namespace Game.Server.Packets.Sending;

public static class CastlePackets
{
    public static CastleYieldMsg Resources(PlayerCastle castle) =>
        new()
        {
            GoldYield = castle.GoldYield,
            GoldTotalCount = castle.Gold,
            GoldMax = castle.GoldMax,
            CurPopulation = 0,
            MaxPopulation = castle.MaxPopulation,
            CrystalsCount = castle.Crystals,
        };
}
