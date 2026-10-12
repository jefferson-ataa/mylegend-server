using com.road.yishi.proto.campaign;
using com.road.yishi.proto.novice;
using com.road.yishi.proto.room;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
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

        Assert.Equal(
            [Opcode.RoomCreated, Opcode.MapUpdated, Opcode.RoomEnter, Opcode.CampaignNodeList, Opcode.CampaignFog, Opcode.PlayerMovie],
            sent.Select(packet => packet.Opcode));
        Assert.Equal("08121013" + string.Concat(Enumerable.Repeat("1A13" + new string('0', 38), 18)) + "20914E", Convert.ToHexString(TestPackets.Serialize(Assert.IsType<CampaignFogMsg>(sent[4].Message))));

        var created = RoundTrip(Assert.IsType<RoomCreatedMsg>(sent[0].Message));

        Assert.Equal((1, 10001), (created.CreatedType, created.Room.campaignId));

        var enter = RoundTrip(Assert.IsType<RoomEnterMsg>(sent.Single(packet => packet.Opcode == Opcode.RoomEnter).Message));
        var self = Assert.Single(enter.Players);

        Assert.Equal(1, enter.Result);
        Assert.Equal((2, 2, "Novato", 1, 2, 2, 10001), (self.HeroId, self.PlayerId, self.NickName, self.Grades, self.TemplateId, self.ArmyId, self.CampaignId));
        Assert.Equal((24, 66, true, 0), (self.CurPosX, self.CurPosY, self.OnlineState, self.HeadId));
        Assert.Equal(("", "", ""), (self.Arm, self.Cloth, self.FateSkills));
    }

    [Fact]
    public async Task SendsOnlyTheFieldsTheOriginalServerSends()
    {
        var session = new RecordingSession();

        await HandleAsync(TestPlayers.Novato(session), (int)NoviceRequestType.TrainingCampaign);

        var sent = session.Sent.ToArray();

        Assert.Equal([1, 2], FieldNumbers(TestPackets.Serialize(Assert.IsType<RoomCreatedMsg>(sent[0].Message))));
        Assert.Equal([2], FieldNumbers(TestPackets.Serialize(Assert.IsType<RoomCreatedMsg>(sent[0].Message).Room)));

        var self = Assert.Single(Assert.IsType<RoomEnterMsg>(sent.Single(packet => packet.Opcode == Opcode.RoomEnter).Message).Players);
        int[] absent = [1, 2, 4, 9, 32, 38, 44, 45];

        Assert.Equal(Enumerable.Range(3, 41).Except(absent), FieldNumbers(TestPackets.Serialize(self)));
    }

    [Fact]
    public async Task TheSecondMapRoomSkipsTheLoadingScreenAndStartsWhereTheOriginalDoes()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);
        player.Profile.SetNoviceProcess(15500);

        await HandleAsync(player, (int)NoviceRequestType.TrainingCampaign);

        var created = Assert.IsType<RoomCreatedMsg>(session.Sent.First().Message);
        var self = Assert.Single(Assert.IsType<RoomEnterMsg>(session.Sent.Single(packet => packet.Opcode == Opcode.RoomEnter).Message).Players);

        Assert.Equal((3, 10002), (created.CreatedType, created.Room.campaignId));
        Assert.Equal((70, 68), (self.CurPosX, self.CurPosY));
        Assert.Equal((10002, 70, 68), (player.Campaign.MapId, player.Campaign.PosX, player.Campaign.PosY));
    }

    [Theory]
    [InlineData(0, 8, 1000101)]
    [InlineData(15500, 9, 1000201)]
    public async Task SendsTheNodesOfTheMapAsTheOriginalServerDoes(int noviceProcess, int count, int campDataId)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);
        player.Profile.SetNoviceProcess(noviceProcess);

        await HandleAsync(player, (int)NoviceRequestType.TrainingCampaign);

        var nodes = RoundTrip(Assert.IsType<CampaignNodeListMsg>(session.Sent.Single(packet => packet.Opcode == Opcode.CampaignNodeList).Message)).Nodes;

        Assert.Equal(count, nodes.Count);
        Assert.Contains(nodes, node => node.CampDataId == campDataId);

        var serialized = TestPackets.Serialize(Assert.IsType<CampaignNodeListMsg>(session.Sent.Single(packet => packet.Opcode == Opcode.CampaignNodeList).Message).Nodes[0]);
        int[] absent = [23, 24];

        Assert.Equal(Enumerable.Range(1, 34).Except(absent), FieldNumbers(serialized));
    }

    [Fact]
    public void TheFirstHunterOfTheTrainingIsTheOneOfTheCapture()
    {
        var hunter = TestCampaignNodes.Packets().NodeList(10001).Nodes.Single(node => node.CampDataId == 1000103);

        Assert.Equal((27656, "Caçador", 42, 2101, "1000106"), (hunter.NodeId, hunter.NodeName, hunter.MasterType, hunter.SonType, hunter.NextNodeIds));
        Assert.Equal((1, 45, 58, -1, 121), (hunter.State, hunter.PosX, hunter.PosY, hunter.herotempId, hunter.FightCapaity));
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

        var templates = TestTemplates.Catalog();

        await new CampaignTrainingHandler(TestRules.Default, TestCampaignNodes.Packets(), new ArmyPackets(templates, TestRules.Default), templates, NullLogger<CampaignTrainingHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignTraining), new NoviceReqMsgMsg { Type = type });
    }

    private static int[] FieldNumbers(byte[] body)
    {
        var fields = new List<int>();
        var reader = ProtoReader.State.Create(new ReadOnlyMemory<byte>(body), null);

        try
        {
            int field;
            while ((field = reader.ReadFieldHeader()) > 0)
            {
                fields.Add(field);
                reader.SkipField();
            }
        }
        finally
        {
            reader.Dispose();
        }

        return [.. fields];
    }

    private static TMessage RoundTrip<TMessage>(TMessage message) =>
        Serializer.Deserialize<TMessage>(new MemoryStream(TestPackets.Serialize(message)));
}
