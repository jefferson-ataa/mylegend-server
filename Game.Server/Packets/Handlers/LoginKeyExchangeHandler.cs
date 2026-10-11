using Game.Server.Network;
using com.road.yishi.proto.player;
using Game.Network.Protocol;

namespace Game.Server.Packets.Handlers;

internal static class LoginKeyExchangeHandler
{
    internal static bool TryApply(GameClient client, LoginReqMsg message)
    {
        if (message.Ekeys is not { Length: StreamCipher.KeySize } ekeys || ekeys.Any(value => value is < 0 or > byte.MaxValue))
        {
            return false;
        }

        client.SetEncryptionKeys(Array.ConvertAll(ekeys, value => (byte)value));

        return true;
    }
}
