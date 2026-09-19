using System.Net.Sockets;
using Game.Network.Clients;
using Game.Network.Processing;
using Game.Network.Server;
using Microsoft.Extensions.Logging;

namespace Game.Server;

public class GameClient(
    BaseServer server,
    TcpClient client,
    int transportBufferSize,
    ILogger logger,
    ClientDataProcessor dataProcessor)
    : BaseClient(server, client, transportBufferSize, logger, dataProcessor);
