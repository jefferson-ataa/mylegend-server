using com.road.yishi.proto.player;
using Game.Network.Protocol;
using Game.Sniffer.Core.Protocol;
using ProtoBuf;
using Serilog;

namespace Game.Sniffer.Core.Capture;

// One observed client<->server TCP connection. Functionally the same shape as the earlier
// proxy-based ProxiedConnection: two PacketStreamDecoder instances (one per direction) and the
// same LoginReqMsg-triggered rekey. The only thing that changed is where the bytes come from - a
// TcpDirectionReassembler turning captured segments back into an ordered stream, instead of a
// live socket relay.
//
// Diagnostics (rekey, framing warnings) still go through ILogger - they are operational noise
// any consumer wants regardless of presentation. Successfully decoded packets are pushed out
// through PacketObserved instead of being logged directly: a console tool and a WinForms grid
// want very different things from the same data, and Core has no business picking one.
public sealed class TcpSession
{
    private const ushort LoginRequestOpcode = 20001;

    private readonly string _label;
    private readonly ILogger _logger;
    private readonly PacketStreamDecoder _clientToServer;
    private readonly PacketStreamDecoder _serverToClient;
    private readonly TcpDirectionReassembler _clientToServerReassembler;
    private readonly TcpDirectionReassembler _serverToClientReassembler;

    public TcpSession(string label, ILogger logger)
    {
        _label = label;
        _logger = logger;

        _clientToServer = new PacketStreamDecoder("C->S", logger);
        _serverToClient = new PacketStreamDecoder("S->C", logger);
        _clientToServerReassembler = new TcpDirectionReassembler($"{label} C->S", (bytes, timestamp) => _clientToServer.Feed(bytes, timestamp), logger);
        _serverToClientReassembler = new TcpDirectionReassembler($"{label} S->C", (bytes, timestamp) => _serverToClient.Feed(bytes, timestamp), logger);

        _clientToServer.PacketDecoded += OnClientToServerPacketDecoded;
        _clientToServer.PacketDecoded += decoded => RaiseObserved(PacketDirection.ClientToServer, decoded);
        _serverToClient.PacketDecoded += decoded => RaiseObserved(PacketDirection.ServerToClient, decoded);
    }

    public event Action<ObservedPacket>? PacketObserved;

    public void ObserveClientToServer(uint sequenceNumber, ReadOnlySpan<byte> payload, bool isSyn, DateTimeOffset timestamp) =>
        _clientToServerReassembler.Observe(sequenceNumber, payload, isSyn, timestamp);

    public void ObserveServerToClient(uint sequenceNumber, ReadOnlySpan<byte> payload, bool isSyn, DateTimeOffset timestamp) =>
        _serverToClientReassembler.Observe(sequenceNumber, payload, isSyn, timestamp);

    private void OnClientToServerPacketDecoded(DecodedPacket decoded)
    {
        if (decoded.Header.Code != LoginRequestOpcode)
        {
            return;
        }

        try
        {
            using var stream = new MemoryStream(decoded.Packet, PacketHeader.Size, decoded.Packet.Length - PacketHeader.Size);
            var loginRequest = Serializer.Deserialize<LoginReqMsg>(stream);

            if (loginRequest.Ekeys is not { Length: 8 } ekeys)
            {
                _logger.Warning("[{Label}] LoginReqMsg did not carry 8 ekeys; cannot rekey, further packets will desync", _label);
                return;
            }

            var key = Array.ConvertAll(ekeys, value => (byte)value);

            // Both directions switch together, the instant ekeys are parsed - Docs/04-handshake-
            // login.md section 2: the server's first reply already goes out under the new key.
            _clientToServer.SetKey(key);
            _serverToClient.SetKey(key);

            _logger.Information("[{Label}] Rekeyed both directions from LoginReqMsg.ekeys", _label);
        }
        catch (Exception ex)
        {
            _logger.Warning(ex, "[{Label}] Failed to parse LoginReqMsg for rekeying; further packets will desync", _label);
        }
    }

    private void RaiseObserved(PacketDirection direction, DecodedPacket decoded)
    {
        var name = OpcodeCatalog.TryGet(decoded.Header.Code, out var info) ? info.Name : "?";

        PacketObserved?.Invoke(new ObservedPacket(
            decoded.Timestamp,
            _label,
            direction,
            decoded.Header.Code,
            name,
            decoded.Header.Length,
            decoded.Packet[PacketHeader.Size..],
            decoded.ChecksumOk));
    }
}
