using com.road.yishi.proto.army;
using com.road.yishi.proto.castle;
using Game.Server.GameObjects;

namespace Game.Server.Packets.Sending;

public static class CastlePackets
{
    public static CastleYieldMsg Resources(GamePlayer player) =>
        Resources(player.Castle, player.Pawns.Population);

    public static CastleYieldMsg Resources(PlayerCastle castle, int population) =>
        new()
        {
            GoldYield = castle.GoldYield,
            GoldTotalCount = castle.Gold,
            GoldMax = castle.GoldMax,
            CurPopulation = population,
            MaxPopulation = castle.MaxPopulation,
            CrystalsCount = castle.Crystals,
        };

    public static BaseCastleMsg Base(PlayerCastle castle, int ownerId, string ownerName, int ownerGrades) =>
        Base(castle.CastleId, castle.MapId, castle.PosX, castle.PosY, castle.TemplateId, castle.Type, castle.State, castle.LeftEnergy, castle.VipType, castle.Name, ownerId, ownerName, ownerGrades);

    public static BaseCastleMsg Base(
        int id,
        int mapId,
        int posX,
        int posY,
        int templateId,
        int type,
        int state,
        int leftEnergy,
        int vipType,
        string name,
        int ownerId,
        string ownerName,
        int ownerGrades) =>
        ProtoPresence.MarkAll(new BaseCastleMsg
        {
            Id = id,
            MapId = mapId,
            PosX = posX,
            PosY = posY,
            TemplateId = templateId,
            Type = type,
            OccupyPlayerId = ownerId,
            OccupyPlayerName = ownerName,
            State = state,
            CastleName = name,
            LeftEnergy = leftEnergy,
            Grade = ownerGrades,
            VipType = vipType,
        });
}
