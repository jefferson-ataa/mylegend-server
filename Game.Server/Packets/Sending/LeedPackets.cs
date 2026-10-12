using System.Globalization;
using com.road.yishi.proto.leed;
using com.road.yishi.proto.chat;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;

namespace Game.Server.Packets.Sending;

public sealed class LeedPackets(TemplateCatalog templates, GameRules rules, TimeProvider clock)
{
    private const int SystemChatChannel = 3;

    public LeedUpdatedRspMsg All(GamePlayer player)
    {
        var dayStart = DayStart();
        var shownBegin = player.Leeds.Today((int)LeedType.DailyLogin, dayStart)?.BeginDate ?? dayStart;
        var message = Updated(player);

        message.Leeds.AddRange(templates.All<LeedTempInfo>()
            .OrderByDescending(template => template.TemplateId)
            .Select(template => Data(player, player.Leeds.Today(template.TemplateId, dayStart) ?? new PlayerLeeds.Leed(template.TemplateId, 0, false, shownBegin))));

        return message;
    }

    public LeedUpdatedRspMsg Changed(GamePlayer player, IEnumerable<PlayerLeeds.Leed> leeds)
    {
        var message = Updated(player);
        message.Leeds.AddRange(leeds.Select(leed => Data(player, leed)));

        return message;
    }

    public ChatChannelMsg Raised(int total) => new()
    {
        Channel = SystemChatChannel,
        EncodeMsg = string.Format(CultureInfo.InvariantCulture, rules.DailyGuide.RaisedMessage.Value, total),
    };

    public int Total(GamePlayer player)
    {
        var dayStart = DayStart();

        return templates.All<LeedTempInfo>()
            .Where(template => player.Leeds.Today(template.TemplateId, dayStart) is { IsComplete: true })
            .Sum(template => template.Num);
    }

    public DateTime DayStart()
    {
        var localNow = clock.GetLocalNow().DateTime;
        var start = localNow.Date.AddHours(rules.DailyGuide.ResetHour.Value);

        return localNow >= start ? start : start.AddDays(-1);
    }

    private LeedUpdatedRspMsg Updated(GamePlayer player) => new()
    {
        leedProcess = player.Profile.BoxesOpened(DayStart()),
        totalNum = Total(player),
    };

    private static LeedData Data(GamePlayer player, PlayerLeeds.Leed leed) => new()
    {
        TemplateId = leed.TemplateId,
        UserId = player.PlayerId,
        CurrentCount = leed.CurrentCount,
        BeginDate = leed.BeginDate.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        IsComplete = leed.IsComplete,
    };
}
