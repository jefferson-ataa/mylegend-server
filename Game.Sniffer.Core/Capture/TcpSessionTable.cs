using System.Net;
using Serilog;

namespace Game.Sniffer.Core.Capture;

// Tracks one TcpSession per client connected to the server endpoint being observed. Since the
// capture filter already restricts traffic to that one server ip:port (see NetworkCapture), the
// client's own endpoint is enough to key a session - there is exactly one fixed side per segment.
public sealed class TcpSessionTable(IPEndPoint server, ILogger logger)
{
    private readonly Dictionary<IPEndPoint, TcpSession> _sessions = new();

    public event Action<ObservedPacket>? PacketObserved;

    public void Observe(
        IPEndPoint source,
        IPEndPoint destination,
        uint sequenceNumber,
        ReadOnlySpan<byte> payload,
        bool isSyn,
        bool isFin,
        bool isReset,
        DateTimeOffset timestamp)
    {
        bool clientToServer;
        IPEndPoint client;

        if (destination.Equals(server))
        {
            clientToServer = true;
            client = source;
        }
        else if (source.Equals(server))
        {
            clientToServer = false;
            client = destination;
        }
        else
        {
            // Should not happen given the BPF filter already restricts capture to the server
            // endpoint, but a passive observer must never throw on unexpected input.
            return;
        }

        if (!_sessions.TryGetValue(client, out var session))
        {
            session = new TcpSession(client.ToString(), logger);
            session.PacketObserved += packet => PacketObserved?.Invoke(packet);
            _sessions[client] = session;

            logger.Information("New session with client {Client}", client);
        }

        if (clientToServer)
        {
            session.ObserveClientToServer(sequenceNumber, payload, isSyn, timestamp);
        }
        else
        {
            session.ObserveServerToClient(sequenceNumber, payload, isSyn, timestamp);
        }

        if (isFin || isReset)
        {
            _sessions.Remove(client);
            logger.Information("Session with client {Client} closed", client);
        }
    }
}
