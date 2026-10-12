using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;
using com.road.yishi.proto.player;
using Game.Network.Processing;
using Game.Network.Protocol;
using Game.Server.Packets;
using Microsoft.Extensions.Logging.Abstractions;
using ProtoBuf;

namespace Game.TestClient;

public sealed class HeadlessClient : IAsyncDisposable
{
    private const ushort LoginCode = 20001;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PreferredObjectCreationHandling = JsonObjectCreationHandling.Populate,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly TcpClient _tcp = new();
    private readonly ClientDataProcessor _decoder = new(NullLogger.Instance, ClientDataProcessor.MaxPacketSize);
    private readonly byte[] _buffer = new byte[ClientDataProcessor.MaxPacketSize];
    private StreamCipher _sendCipher = new();
    private int _playerId;

    public async Task ConnectAsync(IPEndPoint server, CancellationToken cancellationToken)
    {
        await _tcp.ConnectAsync(server, cancellationToken);
    }

    public async Task LoginAsync(int playerId, string key, CancellationToken cancellationToken)
    {
        var ekeys = new byte[StreamCipher.KeySize];
        Random.Shared.NextBytes(ekeys);

        _playerId = playerId;
        await SendAsync(LoginCode, Serialize(new LoginReqMsg { Key = key, Ekeys = Array.ConvertAll(ekeys, value => (int)value) }), cancellationToken);

        _sendCipher = new StreamCipher(ekeys);
        _decoder.SetReceiveKey(ekeys);
    }

    public Task SendJsonAsync(ushort code, string json, CancellationToken cancellationToken)
    {
        if (MessageType(code) is not { } type)
        {
            return SendAsync(code, [], cancellationToken);
        }

        var message = JsonSerializer.Deserialize(string.IsNullOrWhiteSpace(json) ? "{}" : json, type, JsonOptions)
            ?? throw new InvalidOperationException($"Empty body for code {code}");

        using var stream = new MemoryStream();
        Serializer.NonGeneric.Serialize(stream, message);

        return SendAsync(code, stream.ToArray(), cancellationToken);
    }

    public async Task SendAsync(ushort code, byte[] body, CancellationToken cancellationToken)
    {
        var packet = new byte[PacketHeader.Size + body.Length];
        PacketHeader.Write(packet, code, _playerId, body);
        BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(4), PacketHeader.ComputeChecksum(packet));

        var encrypted = new byte[packet.Length];
        _sendCipher.Encrypt(packet, encrypted);

        await _tcp.GetStream().WriteAsync(encrypted, cancellationToken);
    }

    public async Task<IReadOnlyList<ReceivedPacket>> ReceiveAsync(TimeSpan quiet, CancellationToken cancellationToken)
    {
        var received = new List<ReceivedPacket>();
        var stream = _tcp.GetStream();

        while (true)
        {
            using var wait = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            wait.CancelAfter(quiet);
            int bytesRead;

            try
            {
                bytesRead = await stream.ReadAsync(_buffer, wait.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return received;
            }

            if (bytesRead == 0)
            {
                return received;
            }

            _decoder.Append(_buffer.AsSpan(0, bytesRead));

            while (_decoder.TryReadPacket(out var header, out var packet) == FrameResult.PacketReady)
            {
                received.Add(Describe(header.Code, packet[PacketHeader.Size..]));
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        _tcp.Dispose();
        await Task.CompletedTask;
    }

    private static ReceivedPacket Describe(ushort code, byte[] body)
    {
        var name = OpcodeCatalog.TryGet(code, out var entry) ? entry.Name : code.ToString();

        if (MessageType(code) is not { } type)
        {
            return new ReceivedPacket(code, name, body, null, null);
        }

        try
        {
            var message = Serializer.NonGeneric.Deserialize(type, new MemoryStream(body));

            return new ReceivedPacket(code, name, body, message, JsonSerializer.Serialize(message, type, JsonOptions));
        }
        catch (ProtoException exception)
        {
            return new ReceivedPacket(code, name, body, null, $"!{type.Name}: {exception.Message}");
        }
    }

    private static Type? MessageType(ushort code) =>
        OpcodeCatalog.TryGet(code, out var entry) && entry.Message is { } name
            ? typeof(LoginReqMsg).Assembly.GetTypes().FirstOrDefault(type => type.Name == name && type.IsClass)
            : null;

    private static byte[] Serialize<TMessage>(TMessage message)
    {
        using var stream = new MemoryStream();
        Serializer.Serialize(stream, message);

        return stream.ToArray();
    }
}

public sealed record ReceivedPacket(ushort Code, string Name, byte[] Body, object? Message, string? Json);
