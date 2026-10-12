using com.road.yishi.proto.quest;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using ProtoBuf;

namespace Game.Server.Tests;

public class QuestPacketsTests
{
    [Fact]
    public void TheUpdateCarriesTheWholeQuestSiteAndTheAcceptedQuests()
    {
        var player = TestPlayers.Heroi(new RecordingSession());

        var message = RoundTrip(new QuestPackets(new UtcClock()).Updated(player, player.Quests.All));

        Assert.Equal(255, message.StatesLength);
        Assert.Equal(player.Profile.QuestSite, message.States);

        var quest = Assert.Single(message.Quests);

        Assert.Equal((80, false, 0, 0, 0, 0), (quest.TemplateId, quest.IsComplete, quest.Condition1, quest.Condition2, quest.Condition3, quest.Condition4));
        Assert.Equal("2026-10-11 18:30:00", quest.AddDate);
    }

    [Fact]
    public void AnUpdateWithoutQuestsStillCarriesTheStates()
    {
        var player = TestPlayers.Novato(new RecordingSession());

        var message = RoundTrip(new QuestPackets(new UtcClock()).Updated(player, []));

        Assert.Empty(message.Quests);
        Assert.True(message.ShouldSerializeStates());
        Assert.Equal(255, message.StatesLength);
    }

    private static QuestUpdatedRspMsg RoundTrip(QuestUpdatedRspMsg message) =>
        Serializer.Deserialize<QuestUpdatedRspMsg>(new MemoryStream(TestPackets.Serialize(message)));

    private sealed class UtcClock : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
