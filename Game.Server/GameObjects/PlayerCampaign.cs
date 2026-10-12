namespace Game.Server.GameObjects;

public sealed class PlayerCampaign
{
    public int MapId { get; private set; }

    public int PosX { get; private set; }

    public int PosY { get; private set; }

    public bool IsOn(int mapId) => MapId != 0 && MapId == mapId;

    public void Enter(int mapId, int posX, int posY)
    {
        MapId = mapId;
        PosX = posX;
        PosY = posY;
    }

    public void MoveTo(int posX, int posY)
    {
        PosX = posX;
        PosY = posY;
    }
}
