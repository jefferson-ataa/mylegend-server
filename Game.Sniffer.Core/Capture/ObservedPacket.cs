namespace Game.Sniffer.Core.Capture;

public enum PacketDirection
{
    ClientToServer,
    ServerToClient,
}

// One fully decoded application-layer packet, ready for a consumer (console logger, WinForms
// grid, whatever) to present however it wants - Game.Sniffer.Core itself has no opinion on
// presentation. Body is the decrypted payload only, header already stripped (PacketHeader.Size
// bytes shorter than Length).
public readonly record struct ObservedPacket(
    DateTimeOffset Timestamp,
    string SessionLabel,
    PacketDirection Direction,
    ushort Code,
    string OpcodeName,
    ushort Length,
    byte[] Body,
    bool ChecksumOk);
