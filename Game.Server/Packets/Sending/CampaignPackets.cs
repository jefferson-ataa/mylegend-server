using com.road.yishi.proto.player;
using Game.Database.Templates.Entities;
using com.road.yishi.proto.campaign;
using com.road.yishi.proto.room;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;

namespace Game.Server.Packets.Sending;

public sealed class CampaignPackets(CampaignNodes campaignNodes)
{
    public static RankListRspMsg Ranks(GamePlayer player, IEnumerable<KeyValuePair<int, int>> ranks)
    {
        var message = new RankListRspMsg();
        message.RankInfoes.AddRange(ranks
            .OrderBy(rank => rank.Key)
            .Select(rank => new RankMsg { UserId = player.PlayerId, CampaignId = rank.Key, Rank = rank.Value }));

        return message;
    }

    private const int FogCellWidth = 110;
    private const int MapNameMovieTarget = 3;
    private const string MapNameMovie = "MOVIE_MAP_NAME";

    public static PlayerMovieMsg MapNameMovieMsg() => new() { MovieTargetType = MapNameMovieTarget, TargetId = 0, MovieType = MapNameMovie, Delay = 0 };

    public static CampaignFogMsg Fog(MapInfo map, int fogCellHeight) =>
        Fog(map.Id, (int)Math.Ceiling(map.Height / (double)fogCellHeight), (int)Math.Ceiling(map.Width / (double)FogCellWidth));

    public static CampaignFogMsg Fog(int mapId, int rows, int columns)
    {
        var fog = new CampaignFogMsg { Row = rows, Col = columns, maptempId = mapId };
        fog.ForArrays.AddRange(Enumerable.Range(0, rows).Select(_ => new byte[columns]));

        return fog;
    }

    public static RoomCreatedMsg RoomCreated(int createdType, int mapId) => new()
    {
        CreatedType = createdType,
        Room = new RoomMsg { campaignId = mapId },
    };

    public static RoomEnterMsg RoomEnter(GamePlayer player, int mapId, int posX, int posY, string arm = "", string cloth = "")
    {
        var profile = player.Profile;

        var self = new RoomPlayerMsg
        {
            CurrentRoomIndex = 0,
            HeroId = player.PlayerId,
            PlayerId = player.PlayerId,
            Grades = profile.Grades,
            NickName = profile.NickName,
            TemplateId = profile.Pic,
            Arm = arm,
            Cloth = cloth,
            ArmyId = player.PlayerId,
            FightingCapacity = 0,
            CurPosX = posX,
            CurPosY = posY,
            CampaignId = mapId,
            OnlineState = true,
            ConsortiaId = 0,
            ConsortiaName = "",
            changeshapeId = 0,
            ArmyState = 0,
            TeamId = 0,
            buffertempId = 0,
            Geste = 0,
            HeadId = 0,
            IsVip = false,
            VipType = 0,
            mounttempId = 0,
            MountGrade = 0,
            Wing = "",
            Hat = "",
            FashionArm = "",
            FashionCloth = "",
            Hide = false,
            Appellid = 0,
            FateSkills = "",
            petTemplateId = 0,
            PetQuqlity = 0,
            PetName = "",
            isNoGet = false,
        };

        var enter = new RoomEnterMsg { Result = 1 };
        enter.Players.Add(self);

        return enter;
    }

    public CampaignNodeListMsg NodeList(int mapId)
    {
        var list = new CampaignNodeListMsg();

        list.Nodes.AddRange(campaignNodes.Of(mapId).Select(node => new CampaignNodeMsg
        {
            NodeId = node.NodeId,
            CampDataId = node.CampDataId,
            NodeName = node.NodeName,
            MasterType = node.MasterType,
            SonType = node.SonType,
            PreNodeIds = node.PreNodeIds,
            NextNodeIds = node.NextNodeIds,
            State = node.State,
            RefreshSpeed = node.RefreshSpeed,
            PosX = node.PosX,
            PosY = node.PosY,
            CurX = node.CurX,
            CurY = node.CurY,
            Level = node.Level,
            StyleType = node.StyleType,
            AttackTypes = node.AttackTypes,
            NameColor = node.NameColor,
            SizeType = node.SizeType,
            Toward = node.Toward,
            Resource = node.Resource,
            ResetX = node.ResetX,
            ResetY = node.ResetY,
            FixX = node.FixX,
            FixY = node.FixY,
            herotempId = node.HeroTemplateId,
            HandlerRange = node.HandlerRange,
            FightCapaity = node.FightCapacity,
            Param1 = node.Param1,
            Param2 = node.Param2,
            Param3 = node.Param3,
            Param4 = node.Param4,
            Param5 = node.Param5,
        }));

        return list;
    }
}
