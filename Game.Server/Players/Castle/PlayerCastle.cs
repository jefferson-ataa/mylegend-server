using Game.Server.Players.Storage;

namespace Game.Server.Players.Castle;

public sealed class PlayerCastle(
    int castleId,
    string name,
    int mapId,
    int posX,
    int posY,
    int templateId,
    int type,
    int state,
    int leftEnergy,
    int vipType,
    int gold,
    int crystals,
    DateTime goldAccruedAt) : PlayerComponent
{
    public int CastleId { get; } = castleId;

    public string Name { get; } = name;

    public int MapId { get; } = mapId;

    public int PosX { get; } = posX;

    public int PosY { get; } = posY;

    public int TemplateId { get; } = templateId;

    public int Type { get; } = type;

    public int State { get; } = state;

    public int LeftEnergy { get; private set; } = leftEnergy;

    public int VipType { get; } = vipType;

    public int Gold { get; private set; } = gold;

    public int Crystals { get; private set; } = crystals;

    public DateTime GoldAccruedAt { get; private set; } = goldAccruedAt;

    public void SetLeftEnergy(int leftEnergy)
    {
        if (LeftEnergy == leftEnergy)
        {
            return;
        }

        LeftEnergy = leftEnergy;
        Changed();
    }

    public void AccrueGold(DateTime utcNow, int yieldPerHour, int goldMax)
    {
        if (utcNow <= GoldAccruedAt)
        {
            return;
        }

        if (yieldPerHour <= 0 || Gold >= goldMax)
        {
            GoldAccruedAt = utcNow;
            Changed();
            return;
        }

        var earned = (long)((Int128)(utcNow - GoldAccruedAt).Ticks * yieldPerHour / TimeSpan.TicksPerHour);

        if (earned == 0)
        {
            return;
        }

        if (Gold + earned >= goldMax)
        {
            Gold = goldMax;
            GoldAccruedAt = utcNow;
        }
        else
        {
            Gold += (int)earned;
            GoldAccruedAt += TimeSpan.FromTicks((long)((Int128)earned * TimeSpan.TicksPerHour / yieldPerHour));
        }

        Changed();
    }

    public bool TrySpend(int gold, int crystals)
    {
        if (gold < 0 || crystals < 0 || Gold < gold || Crystals < crystals)
        {
            return false;
        }

        if (gold == 0 && crystals == 0)
        {
            return true;
        }

        Gold -= gold;
        Crystals -= crystals;
        Changed();

        return true;
    }
}
