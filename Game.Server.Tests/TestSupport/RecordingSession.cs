using System.Collections.Concurrent;
using Game.Server.GameObjects;
using Game.Server.Packets;

namespace Game.Server.Tests.TestSupport;

internal sealed class RecordingSession : IPlayerSession
{
    public ConcurrentQueue<(Opcode Opcode, object? Message)> Sent { get; } = new();

    public bool Disconnected { get; private set; }

    public Task SendAsync<TMessage>(Opcode opcode, TMessage message, int clientId = 0)
    {
        Sent.Enqueue((opcode, message));

        return Task.CompletedTask;
    }

    public void Disconnect() => Disconnected = true;
}
