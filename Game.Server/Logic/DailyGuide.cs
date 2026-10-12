using com.road.yishi.proto.chat;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Packets.Sending;

namespace Game.Server.Logic;

public sealed class DailyGuide(TemplateCatalog templates, LeedPackets packets, TimeProvider clock) : IPlayerListener
{
    public void Attach(GamePlayer player)
    {
        player.LoggedIn += OnLoggedIn;
        player.CampaignCompleted += OnCampaignCompleted;
        player.LandOccupied += OnLandOccupied;
        player.DiamondsSpent += OnDiamondsSpent;
        player.EventsHandled += SendChanged;
    }

    public PlayerLeeds.Leed? Count(GamePlayer player, LeedType type)
    {
        if (templates.Find<LeedTempInfo>((int)type) is not { } template
            || player.Leeds.Count(template.TemplateId, template.PassCount, clock.GetLocalNow().DateTime, packets.DayStart()) is not { } leed)
        {
            return null;
        }

        player.Leeds.MarkChanged(leed);

        return leed;
    }

    private void OnLoggedIn(GamePlayer player) => Count(player, LeedType.DailyLogin);

    private void OnCampaignCompleted(GamePlayer player, int campaignId) => Count(player, LeedType.SingleCampaign);

    private void OnLandOccupied(GamePlayer player, int sonType) => Count(player, LeedType.NaturalMine);

    private void OnDiamondsSpent(GamePlayer player, int amount) => Count(player, LeedType.SpendDiamonds);

    private void SendChanged(GamePlayer player)
    {
        var changed = player.Leeds.TakeChanged();

        if (changed.Count == 0 || !player.LoginDataSent)
        {
            return;
        }

        _ = player.SendAsync(Opcode.LeedUpdated, packets.Changed(player, changed));

        if (changed.Any(leed => leed.IsComplete))
        {
            _ = player.SendAsync(Opcode.ChatChannel, packets.Raised(packets.Total(player)));
        }
    }
}
