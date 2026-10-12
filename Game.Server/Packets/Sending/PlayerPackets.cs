using com.road.yishi.proto.player;
using Game.Database.Templates;
using Game.Server.GameObjects;

namespace Game.Server.Packets.Sending;

public sealed class PlayerPackets(TemplateCatalog templates)
{
    public PlayerMsg Experience(GamePlayer player)
    {
        var profile = player.Profile;

        return new PlayerMsg
        {
            PlayerId = player.PlayerId,
            Grades = profile.Grades,
            Gp = profile.Gp,
            totalGp = profile.TotalGp(templates),
            storeGrade = 0,
        };
    }
}
