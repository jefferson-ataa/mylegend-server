using com.road.yishi.proto.fashion;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.FashionInfo)]
public sealed class FashionInfoHandler(TemplateCatalog templates) : PlayerPacketHandler<EmptyMessage>
{
    private static readonly HashSet<int> FashionSonTypes =
    [
        (int)ItemSonType.FashionWing,
        (int)ItemSonType.FashionHeaddress,
        (int)ItemSonType.FashionWeapon,
        (int)ItemSonType.FashionClothes,
    ];

    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        var fashionIds = templates.All<ItemTempInfo>()
            .Where(item => FashionSonTypes.Contains(item.SonType))
            .Select(item => item.TemplateId)
            .Order()
            .ToArray();

        _ = player.SendAsync(Opcode.FashionBook, new FashionMsg { FashionIds = fashionIds });

        return ValueTask.CompletedTask;
    }
}
