using System.Net.Sockets;
using Game.Network.Clients;
using Game.Network.Processing;
using Game.Network.Server;
using Game.Server.GameObjects;
using Game.Server.Packets;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Network;

public class GameClient(
    BaseServer server,
    TcpClient client,
    int transportBufferSize,
    ILogger logger,
    ClientDataProcessor dataProcessor)
    : BaseClient(server, client, transportBufferSize, logger, dataProcessor), IPlayerSession
{
    public GamePlayer? Player { get; set; }

    public Task SendAsync<TMessage>(Opcode opcode, TMessage message, int clientId = 0) =>
        BaseClientSendExtensions.SendAsync(this, opcode, message, clientId);
}
