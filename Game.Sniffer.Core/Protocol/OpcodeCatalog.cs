namespace Game.Sniffer.Core.Protocol;

// Known opcode -> (name, protobuf message type), seeded from the same source as
// Game.Server/Packets/Opcode.cs (Docs/04-handshake-login.md and 05-inicializacao-ui.md, verified
// against the decompiled client). This is intentionally a small, hand-maintained subset (the boot
// sequence) out of the ~740 opcodes catalogued by number only in Docs/06-opcodes.md - growing it
// is how more of the protocol gets confirmed over time. Game.Sniffer does not reference
// Game.Server, so this table is kept independently rather than shared.
public static class OpcodeCatalog
{
    private static readonly Dictionary<ushort, OpcodeInfo> Entries = new()
    {
        [20001] = new OpcodeInfo("LoginReqMsg", typeof(com.road.yishi.proto.player.LoginReqMsg)),
        [3] = new OpcodeInfo("PlayerMsg", typeof(com.road.yishi.proto.player.PlayerMsg)),
        [6] = new OpcodeInfo("LoginStateMsg", typeof(com.road.yishi.proto.player.LoginStateMsg)),
        [8224] = new OpcodeInfo("PlayerDataMsg", typeof(com.road.yishi.proto.player.PlayerDataMsg)),
        [4153] = new OpcodeInfo("BaseCastleMsg", typeof(com.road.yishi.proto.army.BaseCastleMsg)),
        [4154] = new OpcodeInfo("BuildingInfoListMsg", typeof(com.road.yishi.proto.building.BuildingInfoListMsg)),
        [4155] = new OpcodeInfo("BuildOrderList", typeof(com.road.yishi.proto.building.BuildOrderList)),
        [4156] = new OpcodeInfo("FriendRelationList", typeof(com.road.yishi.proto.simple.FriendRelationList)),
        [4157] = new OpcodeInfo("LoadFarmRsp", typeof(com.road.yishi.proto.farm.LoadFarmRsp)),
        [4160] = new OpcodeInfo("SystemPropertyMsg", typeof(com.road.yishi.proto.player.SystemPropertyMsg)),
        [4173] = new OpcodeInfo("PlayerAASRefreshMsg", typeof(com.road.yishi.proto.player.PlayerAASRefreshMsg)),
        [4176] = new OpcodeInfo("ChallengeCoolTimeMsg", typeof(com.road.yishi.proto.player.ChallengeCoolTimeMsg)),
        [4233] = new OpcodeInfo("VersionMsg", typeof(com.road.yishi.proto.player.VersionMsg)),
        [4245] = new OpcodeInfo("SNSInfoMsg", typeof(com.road.yishi.proto.simple.SNSInfoMsg)),
        // Empty body per Opcode.cs (SocketSendManager.as:72) - no message type to decode.
        [5020] = new OpcodeInfo("LoginStateRequest", MessageType: null),
        // Sent by SceneManager.as:149; message type not yet confirmed.
        [5035] = new OpcodeInfo("ClientState", MessageType: null),
        [5127] = new OpcodeInfo("NoviceReqMsg", typeof(com.road.yishi.proto.novice.NoviceReqMsgMsg)),

        // Confirmed by grepping the decompiled client (Decs/2(Legend.swf)/scripts) while
        // investigating real captured traffic that showed up as "?" - see the extraction method
        // in Docs/06-opcodes.md. Only 5032 has a confirmed .proto type; the rest only have a
        // confirmed name (either the client's own ProtocolType/AcceptProtocolType constant, or the
        // handler function name where no constant exists) - body still falls back to the generic
        // wire-format dump for those.
        [138] = new OpcodeInfo("GamePlotMsg", MessageType: null), // BaseManager.as:218 (__gamePlotHandler)
        [150] = new OpcodeInfo("ArmyListMsg", MessageType: null), // ArmyManager.as:105 (__getArmyListHandler)
        [100] = new OpcodeInfo("PawnListMsg", MessageType: null), // ArmyManager.as:110 (__recievePawnListHandler; opcode 92 shares it)
        [83] = new OpcodeInfo("ChannelChatMsg", MessageType: null), // ChatManager.as:51 (__channelChatHandler)
        [4434] = new OpcodeInfo("KingContractUpdateMsg", MessageType: null), // KingContractManager.as:52 (__updateKingContractHandler)
        // AcceptProtocolType.as:390 - empty body observed in practice.
        [3841] = new OpcodeInfo("U_G_LOGIN_GATEWAY", MessageType: null),
        // AcceptProtocolType.as:592
        [4162] = new OpcodeInfo("U_C_PLAYER_MOVE", MessageType: null),
        // SocketSendManager.as:269 (sendSessionOverToBattle) - fields mapId, nodeId, cmd.
        [5032] = new OpcodeInfo("CallBackReqMsg", typeof(com.road.yishi.proto.campaign.CallBackReqMsg)),
        // ProtocolType.as:202/200 - part of the campaign anti-tamper counter group documented in
        // Docs/03-protocolo-rede.md (ByteSocket.as:141 checks a sequential counter for these).
        [5124] = new OpcodeInfo("U_C_CAMPAIGN_SYNCPOS", MessageType: null),
        [5125] = new OpcodeInfo("U_C_CAMPAIGN_ARRIVE", MessageType: null),
        // ProtocolType.as:462/466/578/698 - manager setup pings, empty body observed in practice.
        [8320] = new OpcodeInfo("C_LUCKY_FRFRESH", MessageType: null),
        [8466] = new OpcodeInfo("C_REFININGSOUL_FRFRESH", MessageType: null),
        [8530] = new OpcodeInfo("C_MOUNT_AVATARLIST", MessageType: null),
        [8625] = new OpcodeInfo("C_FASHION_INFO", MessageType: null),
    };

    public static bool TryGet(ushort code, out OpcodeInfo info) => Entries.TryGetValue(code, out info);
}

public readonly record struct OpcodeInfo(string Name, Type? MessageType);
