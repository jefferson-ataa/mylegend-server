namespace Game.Server.Packets;

// Opcodes confirmed by Docs/06-opcodes.md's "Caminho de boot" table, cross-referenced against
// Docs/04-handshake-login.md and the client's decompiled sources. Values match
// Game.Network.Protocol.PacketHeader.Code (ushort). Direction is from the server's point of view.
//
// This is a small, verified subset of the full catalog (345 outgoing / 397 incoming opcodes per
// 06-opcodes.md) - only the boot/login sequence, where the message type for each code is
// unambiguous. Extend as more opcodes get a confirmed message type.
public enum Opcode : ushort
{
    /// <summary>Client -> Server. LoginReqMsg. SocketSendManager.as:60.</summary>
    LoginReqMsg = 20001,

    /// <summary>Server -> Client. PlayerMsg. PlayerManager.as:432.</summary>
    PlayerMsg = 3,

    /// <summary>Server -> Client. LoginStateMsg. BaseManager.as:1019.</summary>
    LoginStateMsg = 6,

    /// <summary>Client -> Server. PlayerDataMsg (loginDataReq). SocketSendManager.as:79.</summary>
    PlayerDataMsg = 8224,

    /// <summary>Server -> Client. BaseCastleMsg. LoginInitDataAccept.as.</summary>
    BaseCastleMsg = 4153,

    /// <summary>Server -> Client. BuildingInfoListMsg. LoginInitDataAccept.as.</summary>
    BuildingInfoListMsg = 4154,

    /// <summary>Server -> Client. BuildOrderList. LoginInitDataAccept.as.</summary>
    BuildOrderList = 4155,

    /// <summary>Server -> Client. FriendRelationList. LoginInitDataAccept.as.</summary>
    FriendRelationList = 4156,

    /// <summary>Server -> Client. LoadFarmRsp. LoginInitDataAccept.as.</summary>
    LoadFarmRsp = 4157,

    /// <summary>Server -> Client. SystemPropertyMsg. LoginInitDataAccept.as.</summary>
    SystemPropertyMsg = 4160,

    /// <summary>Server -> Client. PlayerAASRefreshMsg. LoginInitDataAccept.as.</summary>
    PlayerAASRefreshMsg = 4173,

    /// <summary>Server -> Client. ChallengeCoolTimeMsg. LoginInitDataAccept.as.</summary>
    ChallengeCoolTimeMsg = 4176,

    /// <summary>Server -> Client. VersionMsg. LoginInitDataAccept.as.</summary>
    VersionMsg = 4233,

    /// <summary>Server -> Client. SNSInfoMsg. LoginInitDataAccept.as.</summary>
    SNSInfoMsg = 4245,

    /// <summary>Client -> Server, empty body (loginState). SocketSendManager.as:72.</summary>
    LoginStateRequest = 5020,

    /// <summary>Client -> Server, client state. SocketSendManager.as:98.</summary>
    ClientState = 5035,

    /// <summary>Client -> Server. NoviceReqMsg. BaseManager.as:1045.</summary>
    NoviceReqMsg = 5127,
}
