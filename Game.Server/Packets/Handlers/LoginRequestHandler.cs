using com.road.yishi.proto.player;
using Game.Network.Protocol;
using Game.Server.Packets.Dispatch;
using Game.Server.World;
using Serilog;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.LoginReqMsg)]
public sealed class LoginRequestHandler : PacketHandler<LoginReqMsg>
{
    public override void Handle(GameClient client, in PacketHeader header, LoginReqMsg message)
    {
        Log.Information(
            "LoginReqMsg from client {ClientId}: headerClientId={HeaderClientId} key={Key} ekeys=[{Ekeys}]",
            client.Id,
            header.ClientId,
            message.Key,
            string.Join(',', message.Ekeys ?? []));

        client.Player = new GamePlayer(client)
        {
            PlayerId = header.ClientId,
            LoginKey = message.Key,
        };
    }
}
