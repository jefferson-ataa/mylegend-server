using System.Globalization;
using com.road.yishi.proto.army;
using com.road.yishi.proto.building;
using com.road.yishi.proto.farm;
using com.road.yishi.proto.player;
using com.road.yishi.proto.simple;
using Game.Server.Infrastructure;
using Game.Server.Packets;
using Game.Server.Packets.Sending;
using Game.Server.Players.Profile;

namespace Game.Server.Players.Login;

public sealed class LoginPackets(ServerSettings settings, TimeProvider clock)
{
    public const int ColosseumChallengeCount = 10;

    public PlayerMsg PlayerInfo(GamePlayer player)
    {
        var profile = player.Profile;

        return ProtoPresence.MarkAll(new PlayerMsg
        {
            PlayerId = player.PlayerId,
            NickName = profile.NickName,
            Sex = profile.Sex,
            Pic = profile.Pic,
            Camp = profile.Camp,
            Point = profile.Point,
            GiftToken = profile.GiftToken,
            QuestSiteLen = profile.QuestSite.Length,
            QuestSite = profile.QuestSite.ToArray(),
            Grades = profile.Grades,
            Gp = profile.Gp,
            Repute = profile.Repute,
            NoviceProcess = profile.NoviceProcess,
            Job = profile.Job,
            ServerName = settings.ServerName,
            signDate = Format(LocalNow()),
            Order = new PlayerOrderMsg { PlayerId = player.PlayerId },
        });
    }

    public void SendInitData(GamePlayer player)
    {
        var now = LocalNow();

        _ = player.SendAsync(Opcode.SendVersion, ProtoPresence.MarkAll(new VersionMsg()));

        _ = player.SendAsync(Opcode.SendSysProperty, new SystemPropertyMsg
        {
            SysCurtime = Format(now),
            sysstarTime = Format(settings.OpenedAt),
        });

        _ = player.SendAsync(Opcode.ChallengeTime, ProtoPresence.MarkAll(new ChallengeCoolTimeMsg
        {
            TotalCount = ColosseumChallengeCount,
            totalbuyCount = ColosseumChallengeCount,
        }));

        _ = player.SendAsync(Opcode.ChallengeTime, ProtoPresence.MarkAll(new ChallengeCoolTimeMsg
        {
            ChallengeCount = ColosseumChallengeCount,
            Type = 1,
        }));

        _ = player.SendAsync(Opcode.LoadBuild, Buildings(player));
        _ = player.SendAsync(Opcode.LoadBuildOrder, BuildOrders(player, now));
        _ = player.SendAsync(Opcode.LoadCastle, Castle(player));
        _ = player.SendAsync(Opcode.LoadWater, new LoadFarmRsp());
        _ = player.SendAsync(Opcode.LoadFriendList, ProtoPresence.MarkAll(new FriendRelationList()));
        _ = player.SendAsync(Opcode.SnsReq, ProtoPresence.MarkAll(new SNSInfoMsg()));

        _ = player.SendAsync(Opcode.PlayerAasRefresh, ProtoPresence.MarkAll(new PlayerAASRefreshMsg
        {
            isCloseAAS = true,
        }));
    }

    public void SendLoginState(GamePlayer player) =>
        _ = player.SendAsync(Opcode.PlayerLoginState, new LoginStateMsg
        {
            PlayerId = player.PlayerId,
            State = RestorableState(player.Profile.LoginState),
        });

    private static BuildingInfoListMsg Buildings(GamePlayer player)
    {
        var message = new BuildingInfoListMsg { Result = true };

        message.Buildings.AddRange(player.Buildings.All.Select(building => ProtoPresence.MarkAll(new BuildingInfoMsg
        {
            UserId = player.PlayerId,
            BuildingId = building.Id,
            TemplateId = building.TemplateId,
            SonType = building.SonType,
            Propterty1 = building.Property1,
            Propterty2 = building.Property2,
        })));

        return message;
    }

    private BuildOrderList BuildOrders(GamePlayer player, DateTime now)
    {
        var message = new BuildOrderList();

        message.BuildOrders.AddRange(player.BuildQueue.All.Select(order =>
        {
            var beginTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(order.BeginTime, DateTimeKind.Utc), clock.LocalTimeZone);

            return ProtoPresence.MarkAll(new OrderInfoMsg
            {
                OrderId = order.OrderId,
                OrderType = order.OrderType,
                RemainTime = Math.Max(0, order.NeedTime - (int)(now - beginTime).TotalSeconds),
                UserId = player.PlayerId,
                BeginTime = Format(beginTime),
                NeedTime = order.NeedTime,
            });
        }));

        return message;
    }

    private static BaseCastleMsg Castle(GamePlayer player)
    {
        var castle = player.Castle;

        return ProtoPresence.MarkAll(new BaseCastleMsg
        {
            Id = castle.CastleId,
            MapId = castle.MapId,
            PosX = castle.PosX,
            PosY = castle.PosY,
            TemplateId = castle.TemplateId,
            Type = castle.Type,
            OccupyPlayerId = player.PlayerId,
            OccupyPlayerName = player.Profile.NickName,
            State = castle.State,
            CastleName = castle.Name,
            LeftEnergy = castle.LeftEnergy,
            Grade = player.Profile.Grades,
            VipType = castle.VipType,
        });
    }

    private static int RestorableState(int loginState) =>
        (ClientState)loginState is ClientState.CampaignMap or ClientState.Battle ? (int)ClientState.Castle : loginState;

    private DateTime LocalNow() => clock.GetLocalNow().DateTime;

    private static string Format(DateTime value) => value.ToString(ServerSettings.DateFormat, CultureInfo.InvariantCulture);
}
