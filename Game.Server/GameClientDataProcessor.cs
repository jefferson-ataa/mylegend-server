using com.road.yishi.proto.player;
using Game.Network.Clients;
using Game.Network.Processing;
using Game.Network.Protocol;
using Microsoft.Extensions.Logging;
using ProtoBuf;

namespace Game.Server;

public class GameClientDataProcessor(ILogger logger, int transportBufferSize)
    : ClientDataProcessor(logger, transportBufferSize)
{
    // Only opcodes with a message type confirmed by Docs/04-handshake-login.md and
    // Docs/06-opcodes.md are handled here. Everything else falls back to the base's hex log.
    private const ushort LoginRequestCode = 20001;

    protected override void HandlePacket(BaseClient client, in PacketHeader header, ReadOnlySpan<byte> body)
    {
        switch (header.Code)
        {
            case LoginRequestCode:
                HandleLoginRequest(client, body);
                return;

            default:
                base.HandlePacket(client, header, body);
                return;
        }
    }

    private void HandleLoginRequest(BaseClient client, ReadOnlySpan<byte> body)
    {
        var request = Serializer.Deserialize<LoginReqMsg>(body);

        Logger.LogInformation(
            "LoginReqMsg from client {ClientId}: playerId={PlayerId} key={Key} ekeys=[{Ekeys}]",
            client.Id,
            request.PlayerId,
            request.Key,
            string.Join(',', request.Ekeys ?? []));
    }
}
