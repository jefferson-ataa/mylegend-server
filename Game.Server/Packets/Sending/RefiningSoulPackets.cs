using System.Globalization;
using com.road.yishi.proto.lucky;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;

namespace Game.Server.Packets.Sending;

public sealed class RefiningSoulPackets(TemplateCatalog templates, GameRules rules, TimeProvider clock)
{
    public int MinPlayerLevel => Setting("RefiningSoul_Grades");

    public int DailyCount => Setting("RefiningSoul_Count");

    public int BarracksMultiplier => Setting("RefiningSoul_ArmyHouseMut");

    public int ResidenceMultiplier => Setting("RefiningSoul_PeopleMut");

    public PlayerRefiningSoulMsg Refreshed(GamePlayer player, int soul)
    {
        var done = player.Profile.RefiningsToday(clock.GetLocalNow().DateTime, rules.SoulRefining.ResetHour.Value);

        return new PlayerRefiningSoulMsg
        {
            Count = done,
            remainCount = Math.Max(0, DailyCount - done),
            Soul = soul,
        };
    }

    private int Setting(string name) =>
        int.Parse(templates.All<ConfigInfo>().First(config => config.ConfigName == name).ConfigValue, CultureInfo.InvariantCulture);
}
