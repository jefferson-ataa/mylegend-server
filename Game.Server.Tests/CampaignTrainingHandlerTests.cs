using com.road.yishi.proto.novice;
using com.road.yishi.proto.room;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using ProtoBuf;

namespace Game.Server.Tests;

public class CampaignTrainingHandlerTests
{
    [Fact]
    public async Task AFreshAccountGetsTheRoomOfTheFirstTrainingMapAndItsOwnArmyInside()
    {
        var session = new RecordingSession();

        await HandleAsync(TestPlayers.Novato(session), (int)NoviceRequestType.TrainingCampaign);

        var sent = session.Sent.ToArray();

        Assert.Equal([Opcode.RoomCreated, Opcode.RoomEnter], sent.Select(packet => packet.Opcode));

        var created = RoundTrip(Assert.IsType<RoomCreatedMsg>(sent[0].Message));

        Assert.Equal(1, created.CreatedType);
        Assert.Equal((2, 10001, 2, "Trilhas de Llane", 1), (created.Room.RoomId, created.Room.campaignId, created.Room.MasterId, created.Room.Name, created.Room.Capacity));

        var enter = RoundTrip(Assert.IsType<RoomEnterMsg>(sent[1].Message));
        var self = Assert.Single(enter.Players);

        Assert.Equal(1, enter.Result);
        Assert.Equal((2, "Novato", 1, 2, 10001), (self.PlayerId, self.NickName, self.Grades, self.TemplateId, self.CampaignId));
        Assert.Equal((29, 65, true), (self.CurPosX, self.CurPosY, self.OnlineState));
        Assert.Equal(("", "", ""), (self.Arm, self.Cloth, self.FateSkills));
        Assert.False(self.ShouldSerializeServerName());
    }

    [Theory]
    [InlineData(15300, 10001)]
    [InlineData(15500, 10002)]
    [InlineData(18500, 10002)]
    public async Task TheMapFollowsTheTutorialStep(int noviceProcess, int mapId)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);
        player.Profile.SetNoviceProcess(noviceProcess);

        await HandleAsync(player, (int)NoviceRequestType.TrainingCampaign);

        Assert.Equal(mapId, Assert.IsType<RoomCreatedMsg>(session.Sent.First().Message).Room.campaignId);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 0)]
    [InlineData(1, 18600)]
    public async Task IgnoresAnotherRequestTypeOrAPlayerPastTheTraining(int type, int noviceProcess)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);
        player.Profile.SetNoviceProcess(noviceProcess);

        await HandleAsync(player, type);

        Assert.Empty(session.Sent);
    }

    private static async Task HandleAsync(GamePlayer player, int type)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new CampaignTrainingHandler(TestTemplates.Catalog(), TestRules.Default, NullLogger<CampaignTrainingHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignTraining), new NoviceReqMsgMsg { Type = type });
    }

    private static TMessage RoundTrip<TMessage>(TMessage message) =>
        Serializer.Deserialize<TMessage>(new MemoryStream(TestPackets.Serialize(message)));
}
