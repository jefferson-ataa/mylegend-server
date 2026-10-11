using System.Net.Sockets;
using Game.Network.Clients;
using Game.Network.Processing;
using Game.Network.Server;
using Game.Server.Packets;
using Game.Server.Packets.Sending;
using Game.Server.Players;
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

    // Calls the extension explicitly: it shares a name with this method, and an instance method
    // beats an extension method in overload resolution - this.SendAsync(...) would recurse.
    public Task SendAsync<TMessage>(Opcode opcode, TMessage message, int clientId = 0) =>
        BaseClientSendExtensions.SendAsync(this, opcode, message, clientId);
}
