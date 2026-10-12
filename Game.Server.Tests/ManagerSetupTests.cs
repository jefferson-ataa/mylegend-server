using com.road.yishi.proto.campaign;
using com.road.yishi.proto.consortia;
using com.road.yishi.proto.fashion;
using com.road.yishi.proto.leed;
using com.road.yishi.proto.shop;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using ProtoBuf;

namespace Game.Server.Tests;

public class ManagerSetupTests
{
    [Fact]
    public async Task TheGuildInvitesTheShopAndTheMountsAnswerAsInTheCapture()
    {
        var (player, session) = NewPlayer();

        await new InviteInfoListHandler().HandleAsync(Client(player), TestPacketHeader.For(Opcode.InviteInfoList), new EmptyMessage());
        await new ShopHasBuyHandler().HandleAsync(Client(player), TestPacketHeader.For(Opcode.ShopHasBuy), new EmptyMessage());
        await new MountAvatarListHandler().HandleAsync(Client(player), TestPacketHeader.For(Opcode.MountAvatarList), new EmptyMessage());

        var sent = session.Sent.ToList();

        Assert.Equal([Opcode.InviteInfoListed, Opcode.ShopHasBought, Opcode.MountAvatarListed], sent.Select(packet => packet.Opcode));
        Assert.Equal("", Serialize(Assert.IsType<ConsortiaUserInviteInfoListRspMsg>(sent[0].Message)));
        Assert.Equal("", Serialize(Assert.IsType<ShopMsg>(sent[1].Message)));
        Assert.Equal("1000", Serialize(Assert.IsType<MountAvatarMsg>(sent[2].Message)));
    }

    [Fact]
    public async Task TheFashionBookListsEveryFashionTemplate()
    {
        var (player, session) = NewPlayer();

        await new FashionInfoHandler(TestTemplates.Catalog()).HandleAsync(Client(player), TestPacketHeader.For(Opcode.FashionInfo), new EmptyMessage());

        var (opcode, message) = Assert.Single(session.Sent);

        Assert.Equal(Opcode.FashionBook, opcode);
        Assert.Equal("18B5C44218E5AE44", Serialize(Assert.IsType<FashionMsg>(message)));
    }

    [Fact]
    public async Task BelowLevelFourteenTheAlchemyTheSoulRefiningAndTheDayGuideGetNoAnswer()
    {
        var (player, session) = NewPlayer();

        await new LuckyRefreshHandler(TestRules.Default, new AlchemyPackets(TestRules.Default, TimeProvider.System), NullLogger<LuckyRefreshHandler>.Instance).HandleAsync(Client(player), TestPacketHeader.For(Opcode.LuckyRefresh), new EmptyMessage());
        await new RefiningSoulRefreshHandler(new RefiningSoulPackets(TestTemplates.Catalog(), TestRules.Default, TimeProvider.System), NullLogger<RefiningSoulRefreshHandler>.Instance).HandleAsync(Client(player), TestPacketHeader.For(Opcode.RefiningSoulRefresh), new EmptyMessage());
        await new LeedClientHandler(NullLogger<LeedClientHandler>.Instance).HandleAsync(Client(player), TestPacketHeader.For(Opcode.LeedClient), new ClientReqMsg { TemplateId = 1 });

        Assert.Empty(session.Sent);
    }

    private static (GamePlayer Player, RecordingSession Session) NewPlayer()
    {
        var session = new RecordingSession();

        return (TestPlayers.Heroi(session), session);
    }

    private static GameClient Client(GamePlayer player)
    {
        var client = FakeClientFactory.Create();
        client.Player = player;

        return client;
    }

    private static string Serialize(object message)
    {
        using var stream = new MemoryStream();
        Serializer.NonGeneric.Serialize(stream, message);

        return Convert.ToHexString(stream.ToArray());
    }
}
