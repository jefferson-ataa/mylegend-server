using com.road.yishi.proto.chat;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Packets.Sending;

namespace Game.Server.Logic;

public sealed class DailyGuide(TemplateCatalog templates, LeedPackets packets, TimeProvider clock)
{
    public ChatChannelMsg? Count(GamePlayer player, LeedType type, bool send = true)
    {
        if (templates.Find<LeedTempInfo>((int)type) is not { } template
            || player.Leeds.Count(template.TemplateId, template.PassCount, clock.GetLocalNow().DateTime, packets.DayStart()) is not { } leed)
        {
            return null;
        }

        if (send)
        {
            _ = player.SendAsync(Opcode.LeedUpdated, packets.Changed(player, leed));
        }

        return leed.IsComplete ? packets.Raised(packets.Total(player)) : null;
    }
}
