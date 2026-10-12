using System.Reflection;
using Game.Server.Enums;
using Game.Server.Packets;
using Game.Server.Packets.Dispatch;

namespace Game.Server.Tests;

public class OpcodeCatalogTests
{
    private static readonly IReadOnlyList<(ushort Code, Type Message)> Handlers = typeof(PacketAttribute).Assembly.GetTypes()
        .Select(type => (Type: type, Attribute: type.GetCustomAttribute<PacketAttribute>()))
        .Where(found => found.Attribute is not null)
        .Select(found => (found.Attribute!.Code, found.Type.GetInterfaces()
            .Single(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IPacketHandler<>))
            .GetGenericArguments()[0]))
        .ToList();

    [Fact]
    public void EveryOpcodeOfTheEnumIsACodeOfTheClient()
    {
        var unknown = Enum.GetValues<Opcode>().Where(opcode => !OpcodeCatalog.TryGet((ushort)opcode, out _));

        Assert.Empty(unknown);
    }

    [Fact]
    public void TheServerHandlesOnlyWhatTheClientSendsAndNamesOnlyWhatItReceivesOtherwise()
    {
        var handled = Handlers.Select(handler => handler.Code).ToHashSet();
        var wrong = Enum.GetValues<Opcode>()
            .Distinct()
            .Select(opcode => (Opcode: opcode, Direction: OpcodeCatalog.TryGet((ushort)opcode, out var entry) ? entry.Direction : null))
            .Where(found => found.Direction != (handled.Contains((ushort)found.Opcode) ? "send" : "receive"))
            .Select(found => $"{found.Opcode} ({(ushort)found.Opcode}, {found.Direction})");

        Assert.Empty(wrong);
    }

    [Fact]
    public void EveryHandlerReadsTheMessageTheClientSends()
    {
        var wrong = Handlers
            .Where(handler => handler.Message != typeof(EmptyMessage)
                && OpcodeCatalog.TryGet(handler.Code, out var entry)
                && entry.Message is { } message
                && message != handler.Message.Name)
            .Select(handler => $"{handler.Code}: {handler.Message.Name}");

        Assert.Empty(wrong);
    }
}
