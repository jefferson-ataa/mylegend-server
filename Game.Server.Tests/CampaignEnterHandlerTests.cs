using com.road.yishi.proto.campaign;
using Game.Database.Templates;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using ProtoBuf;
using System.Net;

namespace Game.Server.Tests;

public class CampaignEnterHandlerTests
{
    private const string CapturedRoom = "0801120310F307";
    private const string CapturedMovie = "080310001A0E4D4F5649455F4D41505F4E414D452000";
    private const string CapturedPlot = "080010031A9901080110011813220454696E612A0032003A86014772616E6465204CC3AD6465722C203C666F6E7420636F6C6F723D2723656630313031273E3C623E4C6F626F7320646F20506173746F3C2F623E3C2F666F6E743E20657374C3A36F2061746163616E646F206F20706F766F20706572746F206465206E6F737361206369646164652C2063617573616E646F206D7569746F732064616E6F732E1A740802100018022209626F6D626C6F6D31322A0032003A5D4573736120C3A92061203C666F6E7420636F6C6F723D2723656630313031273E3C623E546F636120646F73204C6F626F733C2F623E3C2F666F6E743E2C206F6E6465206F73204C6F626F7320646F20506173746F207265736964656D2E1A62080510011813220454696E612A0032003A50466F7261206F73204C6F626F732C2064656E74726F20646120746F636120657374C3A36F20657370616C6861646F732070657274656E636573206465207669616A616E746573206174616361646F732E1A630806100018022209626F6D626C6F6D31322A0032003A4C5061726120676172616E7469722061207365677572616EC3A76120646F20706F766F2C20707265636973616D6F7320656C696D696E6172206573736120546F636120646F73204C6F626F7321";
    private const string CapturedNotice = "08031A2F456E74726F75206E6F205B546F636120646F73204C6F626F735D2C20323020656E657267696120646564757A696461";
    private static readonly string CapturedFog = "08181013" + string.Concat(Enumerable.Repeat("1A13" + new string('0', 38), 24)) + "20F307";

    [Fact]
    public async Task EnteringTheWolfDenSpendsTheEnergyAndSendsTheCapturedEntry()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, weary: 200, nickName: "bomblom12");

        await EnterAsync(player, 1001);

        var sent = session.Sent.ToList();

        Assert.Equal(
            [Opcode.RoomCreated, Opcode.MapUpdated, Opcode.RoomEnter, Opcode.CampaignNodeList, Opcode.CampaignFog, Opcode.PlayerMovie, Opcode.Plot, Opcode.PlayerInfo, Opcode.ChatChannel],
            sent.Select(packet => packet.Opcode));
        Assert.Equal((1011, 18, 86, 180), (player.Campaign.MapId, player.Campaign.PosX, player.Campaign.PosY, player.Profile.Weary));
        Assert.Equal(CapturedRoom, Serialize(sent[0].Message!));
        Assert.Equal(CapturedFog, Serialize(sent[4].Message!));
        Assert.Equal(CapturedMovie, Serialize(sent[5].Message!));
        Assert.Equal(CapturedPlot, Serialize(sent[6].Message!));
        Assert.Equal(CapturedNotice, Serialize(sent[8].Message!));
        Assert.Equal(10, Assert.IsType<CampaignNodeListMsg>(sent[3].Message).Nodes.Count);
        Assert.True(player.Profile.IsDirty);
    }

    [Fact]
    public async Task WithoutEnoughEnergyThePlayerEntersWithoutGainsAndKeepsTheEnergy()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, weary: 19);

        await EnterAsync(player, 1001);

        Assert.Equal((1011, 19, true), (player.Campaign.MapId, player.Profile.Weary, player.Campaign.WithoutGains));
        Assert.Equal(Opcode.PlayerInfo, session.Sent.Last().Opcode);
        Assert.DoesNotContain(session.Sent, sent => sent.Opcode == Opcode.ChatChannel);
    }

    [Theory]
    [InlineData(200, 1)]
    [InlineData(200, 9999)]
    public async Task OutsideANormalCampaignNothingHappens(int weary, int campaignId)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, weary: weary);

        await EnterAsync(player, campaignId);

        Assert.Empty(session.Sent);
        Assert.Equal((0, weary), (player.Campaign.MapId, player.Profile.Weary));
    }

    [Fact]
    public async Task APlayerAlreadyOnACampaignCannotEnterAnother()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, weary: 200);
        player.Campaign.Enter(10002, 70, 68);

        await EnterAsync(player, 1001);

        Assert.Empty(session.Sent);
    }

    private static ValueTask EnterAsync(GamePlayer player, int campaignId)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;
        var templates = TestTemplates.Catalog();

        return new CampaignEnterHandler(
                templates,
                TestRules.Default,
                TestCampaignNodes.Default,
                TestCampaignNodes.Scripts,
                TestCampaignNodes.Packets(),
                TestCampaignNodes.ScriptPackets(),
                new ArmyPackets(templates, TestRules.Default),
                new LoginPackets(new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null), new BuildQueuePackets(TimeProvider.System), templates, TimeProvider.System),
                TestCampaignNodes.Patrol(),
                TimeProvider.System,
                NullLogger<CampaignEnterHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignEnter), new CampaignReqMsg { ParaInt1 = 1, ParaInt2 = campaignId });
    }

    private static string Serialize(object message)
    {
        using var stream = new MemoryStream();
        Serializer.NonGeneric.Serialize(stream, message);

        return Convert.ToHexString(stream.ToArray());
    }
}
