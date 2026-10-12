using com.road.yishi.proto.item;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using ProtoBuf;

namespace Game.Server.Tests;

public class ItemPacketsTests
{
    private const string OlderAccountHeroEquipment =
        "0A8801080410F6011802227F08AAC70410D2CC3F1802200128F60130043801400048005213323030302D30312D30312030303A30303A303058018801009001FFFFFFFFFFFFFFFFFF019801FFFFFFFFFFFFFFFFFF01A001FFFFFFFFFFFFFFFFFF01A801FFFFFFFFFFFFFFFFFF01B00182A604B80100C00100C80100D00100D80100E0019F02EA01008802000A8801080410F6011804227F08A2C70410B2A7411804200128F60130043801400048005213323030302D30312D30312030303A30303A303058018801009001FFFFFFFFFFFFFFFFFF019801FFFFFFFFFFFFFFFFFF01A001FFFFFFFFFFFFFFFFFF01A801FFFFFFFFFFFFFFFFFF01B001E6A604B80100C00100C80100D00100D80100E0019F02EA0100880200";

    private const string CollectedWeapon =
        "0A8601080110001800227E08DAC70610A2E23D18002001280030013801400048005213323030302D30312D30312030303A30303A303058018801009001FFFFFFFFFFFFFFFFFF019801FFFFFFFFFFFFFFFFFF01A001FFFFFFFFFFFFFFFFFF01A801FFFFFFFFFFFFFFFFFF01B001BAA404B80100C00100C80100D00100D80101E001BF02EA0100880200";

    private const string EquippedWeapon =
        "0A880108041093021800227F08DAC70610A2E23D1800200128930230043801400048005213323030302D30312D30312030303A30303A303058018801009001FFFFFFFFFFFFFFFFFF019801FFFFFFFFFFFFFFFFFF01A001FFFFFFFFFFFFFFFFFF01A801FFFFFFFFFFFFFFFFFF01B001BAA404B80100C00100C80100D00100D80100E001BF02EA0100880200";

    private static readonly ItemPackets Packets = new(TestRules.Default);

    [Fact]
    public void TheLoginHeroEquipmentMatchesTheCaptureByteForByte()
    {
        var player = new GamePlayer(287);
        player.Add(new PlayerItems(
        [
            new PlayerItems.Item(74658, 1070002, 4, 246, 4, 1, true, 70502),
            new PlayerItems.Item(74666, 1042002, 4, 246, 2, 1, true, 70402),
        ]));

        var message = Assert.Single(Packets.Login(player));

        Assert.Equal(OlderAccountHeroEquipment, Serialize(message));
    }

    [Fact]
    public void ANewItemInTheBagMatchesTheCollectedWeaponOfTheCapture()
    {
        var message = new ItemMovedListMsg();
        message.Moveds.Add(Packets.Moved(319, new PlayerItems.Item(107482, 1012002, 1, 0, 0, 1, true, 70202), isNew: true));

        Assert.Equal(CollectedWeapon, Serialize(message));
    }

    [Fact]
    public void EquippingTheWeaponSendsTheEmptiedCellThenTheEquippedItemLikeTheCapture()
    {
        var emptied = new ItemMovedListMsg();
        emptied.Moveds.Add(ItemPackets.Removed(1, 0, 0));
        var equipped = new ItemMovedListMsg();
        equipped.Moveds.Add(Packets.Moved(319, new PlayerItems.Item(107482, 1012002, 4, 275, 0, 1, true, 70202), isNew: false));

        Assert.Equal("0A06080110001800", Serialize(emptied));
        Assert.Equal(EquippedWeapon, Serialize(equipped));
    }

    [Fact]
    public void ANewItemTakesTheFirstFreeCellOfTheGeneralBag()
    {
        var items = new PlayerItems(
        [
            new PlayerItems.Item(1, 1012002, 1, 0, 0, 1, true, 70202),
            new PlayerItems.Item(2, 1042002, 4, 1, 1, 1, true, 70402),
            new PlayerItems.Item(3, 2060202, 1, 0, 2, 1, true, 0),
        ]);

        Assert.Equal(1, items.FreePosition(BagType.General, 42));
        Assert.Null(items.FreePosition(BagType.General, 1));
    }

    [Fact]
    public void TheLoginSendsTheGeneralBagByPositionThenTheOtherBags()
    {
        var player = new GamePlayer(1);
        player.Add(new PlayerItems(
        [
            new PlayerItems.Item(3, 1042002, 4, 1, 2, 1, true, 70402),
            new PlayerItems.Item(2, 2060202, 1, 0, 1, 1, true, 0),
            new PlayerItems.Item(1, 1012002, 1, 0, 0, 1, true, 70202),
        ]));

        var messages = Packets.Login(player).ToList();

        Assert.Equal(2, messages.Count);
        Assert.Equal([1012002, 2060202], messages[0].Moveds.Select(moved => moved.Item.TemplateId));
        Assert.Equal([(1, 0, 0), (1, 0, 1)], messages[0].Moveds.Select(moved => (moved.ChangeType, moved.ChangeObjId, moved.ChangePos)));
        Assert.Equal([1042002], messages[1].Moveds.Select(moved => moved.Item.TemplateId));
        Assert.All(messages.SelectMany(message => message.Moveds), moved => Assert.False(moved.Item.IsNew));
    }

    [Fact]
    public void AnEmptyBagSendsNothingAtLogin()
    {
        var player = new GamePlayer(1);
        player.Add(new PlayerItems([]));

        Assert.Empty(Packets.Login(player));
    }

    private static string Serialize(ItemMovedListMsg message)
    {
        using var stream = new MemoryStream();
        Serializer.Serialize(stream, message);

        return Convert.ToHexString(stream.ToArray());
    }
}
