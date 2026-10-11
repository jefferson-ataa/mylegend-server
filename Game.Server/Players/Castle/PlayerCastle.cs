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
    int vipType) : PlayerComponent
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

    public void SetLeftEnergy(int leftEnergy)
    {
        if (LeftEnergy == leftEnergy)
        {
            return;
        }

        LeftEnergy = leftEnergy;
        Changed();
    }
}
