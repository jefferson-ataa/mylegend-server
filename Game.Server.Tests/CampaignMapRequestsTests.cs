using com.road.yishi.proto.campaign;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using ProtoBuf;

namespace Game.Server.Tests;

public class CampaignMapRequestsTests
{
    private const string WolfDenScripts = """
        {
          "source": "test",
          "nodes": [
            {
              "mapId": 1011,
              "campDataId": 101102,
              "steps": [
                {
                  "on": "arrive",
                  "actions": [
                    {
                      "type": "battle",
                      "soldiers": [
                        { "livingId": 3, "tempId": 2011, "type": 1, "side": 2, "pos": 2, "hp": 4, "castTime": 5000, "skillIds": [] },
                        { "livingId": 4, "tempId": 2011, "type": 1, "side": 2, "pos": 8, "hp": 4, "castTime": 5000, "skillIds": [] },
                        { "livingId": 5, "tempId": 10101, "type": 1, "side": 1, "pos": 5, "hp": 4, "castTime": 5000, "skillIds": [] }
                      ],
                      "heroes": []
                    }
                  ]
                }
              ],
              "onVictory": []
            }
          ],
          "questUnlocks": [],
          "specialBattles": {}
        }
        """;

    [Fact]
    public async Task TheUncoveredFogIsEchoedLikeTheCapture()
    {
        var (player, session) = OnWolfDen();
        var request = Serializer.Deserialize<CampaignFogDataListReqMsg>(new MemoryStream(Convert.FromHexString("0A0508FF0210040A0508800310040A050881031004")));

        await new CampaignFogHandler(NullLogger<CampaignFogHandler>.Instance)
            .HandleAsync(Client(player), TestPacketHeader.For(Opcode.CampaignFogData), request);

        var (opcode, message) = Assert.Single(session.Sent);

        Assert.Equal(Opcode.CampaignFogUpdate, opcode);
        Assert.Equal("0A0508FF0210040A0508800310040A050881031004", Serialize(message!));
    }

    [Fact]
    public async Task FogOutsideACampaignIsIgnored()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);

        await new CampaignFogHandler(NullLogger<CampaignFogHandler>.Instance)
            .HandleAsync(Client(player), TestPacketHeader.For(Opcode.CampaignFogData), new CampaignFogDataListReqMsg());

        Assert.Empty(session.Sent);
    }

    [Fact]
    public async Task TheSystemArmiesAreTheEnemySoldiersOfTheMapBattlesLikeTheCapture()
    {
        var (player, session) = OnWolfDen();
        var path = Path.Combine(Path.GetTempPath(), $"campaign-scripts-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, WolfDenScripts);

        try
        {
            await new CampaignSystemArmyHandler(CampaignScripts.Load(path), NullLogger<CampaignSystemArmyHandler>.Instance)
                .HandleAsync(Client(player), TestPacketHeader.For(Opcode.CampaignSystemArmyReq), new CampaignReqMsg { ParaInt1 = 1011 });
            await new CampaignSystemArmyHandler(CampaignScripts.Load(path), NullLogger<CampaignSystemArmyHandler>.Instance)
                .HandleAsync(Client(player), TestPacketHeader.For(Opcode.CampaignSystemArmyReq), new CampaignReqMsg { ParaInt1 = 10001 });
        }
        finally
        {
            File.Delete(path);
        }

        var (opcode, message) = Assert.Single(session.Sent);

        Assert.Equal(Opcode.CampaignSystemArmy, opcode);
        Assert.Equal("10DB0F", Serialize(message!));
    }

    private static (GamePlayer Player, RecordingSession Session) OnWolfDen()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        player.Campaign.Enter(1011, 18, 86);

        return (player, session);
    }

    private static GameClient Client(GamePlayer player)
    {
        GameClient client = FakeClientFactory.Create();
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
