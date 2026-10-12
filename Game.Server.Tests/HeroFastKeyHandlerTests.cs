using com.road.yishi.proto.army;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class HeroFastKeyHandlerTests
{
    [Fact]
    public async Task KeepsTheSkillBarWithoutAnsweringAndTheArmyShowsIt()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);

        await HandleAsync(player, "207,208,-1,-1,-1,");

        Assert.Equal("207,208,-1,-1,-1,", player.Profile.FastKey);
        Assert.True(player.Profile.IsDirty);
        Assert.Empty(session.Sent);
        Assert.Equal("207,208,-1,-1,-1,", new ArmyPackets(TestTemplates.Catalog(), TestRules.Default).Hero(player).FastKey);
    }

    [Fact]
    public void WithoutASavedBarTheArmyShowsTheHeroSkills()
    {
        var player = TestPlayers.Novato(new RecordingSession());

        Assert.Equal("207,208,", new ArmyPackets(TestTemplates.Catalog(), TestRules.Default).Hero(player).FastKey);
    }

    [Theory]
    [InlineData("107,208,")]
    [InlineData("207,abc,")]
    [InlineData("207,208,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,")]
    public async Task IgnoresABarWithSkillsTheHeroDoesNotHave(string fastKey)
    {
        var player = TestPlayers.Novato(new RecordingSession());

        await HandleAsync(player, fastKey);

        Assert.Equal("", player.Profile.FastKey);
        Assert.False(player.Profile.IsDirty);
    }

    private static async Task HandleAsync(GamePlayer player, string fastKey)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new HeroFastKeyHandler(TestTemplates.Catalog(), NullLogger<HeroFastKeyHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.HeroFastKey), new HeroFastKeyMsg { FastKey = fastKey });
    }
}
