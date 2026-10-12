using com.road.yishi.proto.novice;
using Game.Server.Enums;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class NoviceProcessHandlerTests
{
    [Theory]
    [InlineData(26000, true, 26000)]
    [InlineData(27000, true, 27000)]
    [InlineData(26500, true, 25500)]
    [InlineData(25500, true, 25500)]
    [InlineData(24000, true, 25500)]
    [InlineData(24000, false, 24000)]
    public async Task OnlyAKnownNodeAheadOfTheStoredStepIsSaved(int saved, bool onlyForward, int expected)
    {
        var player = TestPlayers.Heroi(new RecordingSession());
        GameClient client = FakeClientFactory.Create();
        client.Player = player;
        var rules = TestRules.Default with
        {
            Tutorial = TestRules.Default.Tutorial with
            {
                NoviceProcessOnlyForward = TestRules.Default.Tutorial.NoviceProcessOnlyForward with { Value = onlyForward },
            },
        };

        await new NoviceProcessHandler(TestTemplates.Catalog(), rules, NullLogger<NoviceProcessHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.PlayerNovice), new NoviceReqMsgMsg { NoviceProcess = saved });

        Assert.Equal(expected, player.Profile.NoviceProcess);
        Assert.Equal(expected != 25500, player.Profile.IsDirty);
    }

    [Fact]
    public async Task AFreshAccountSavesTheStepNodeZeroSendsRightAfterTheTutorialStarts()
    {
        var player = TestPlayers.Novato(new RecordingSession());
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new NoviceProcessHandler(TestTemplates.Catalog(), TestRules.Default, NullLogger<NoviceProcessHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.PlayerNovice), new NoviceReqMsgMsg { NoviceProcess = 11000 });

        Assert.Equal(11000, player.Profile.NoviceProcess);
    }
}
