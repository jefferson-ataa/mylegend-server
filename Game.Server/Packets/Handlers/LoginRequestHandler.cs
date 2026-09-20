using com.road.yishi.proto.player;
using Game.Network.Clients;
using Game.Server.Packets.Dispatch;
using Serilog;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.LoginReqMsg)]
public sealed class LoginRequestHandler : PacketHandler<LoginReqMsg>
{
    public override void Handle(BaseClient client, LoginReqMsg message) =>
        Log.Information(
            "LoginReqMsg from client {ClientId}: playerId={PlayerId} key={Key} ekeys=[{Ekeys}]",
            client.Id,
            message.PlayerId,
            message.Key,
            string.Join(',', message.Ekeys ?? []));
}
