namespace Game.Server.GameObjects;

public sealed class PlayerOuterCityArmy
{
    public (int PosX, int PosY)? Position { get; private set; }

    public void MoveTo(int posX, int posY) => Position = (posX, posY);
}
