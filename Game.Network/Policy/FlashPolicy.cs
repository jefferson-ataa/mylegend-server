using System.Net.Sockets;
using System.Text;

namespace Game.Network.Policy;

public static class FlashPolicy
{
    public const int MaxRequestSize = 64;

    private static readonly byte[] ResponseBytes =
    [
        .. Encoding.ASCII.GetBytes(string.Join('\n',
            "<?xml version=\"1.0\"?>",
            "<cross-domain-policy>",
            "<allow-access-from domain=\"*\" to-ports=\"*\" secure=\"false\"/>",
            "</cross-domain-policy>")),
        0,
    ];

    public static ReadOnlySpan<byte> Request => "<policy-file-request/>"u8;

    public static ReadOnlySpan<byte> Response => ResponseBytes;

    public static bool IsRequestStart(ReadOnlySpan<byte> firstBytes) =>
        !firstBytes.IsEmpty && firstBytes[0] == (byte)'<';

    public static async Task<bool> ServeAsync(Socket socket, ReadOnlyMemory<byte> alreadyReceived, CancellationToken cancellationToken)
    {
        var request = new byte[MaxRequestSize];
        var received = Math.Min(alreadyReceived.Length, MaxRequestSize);

        alreadyReceived.Span[..received].CopyTo(request);

        while (Array.IndexOf(request, (byte)0, 0, received) < 0 && received < MaxRequestSize)
        {
            var bytesRead = await socket.ReceiveAsync(request.AsMemory(received), cancellationToken);

            if (bytesRead == 0)
            {
                break;
            }

            received += bytesRead;
        }

        var terminator = Array.IndexOf(request, (byte)0, 0, received);
        var content = request.AsSpan(0, terminator < 0 ? received : terminator);

        if (!content.SequenceEqual(Request))
        {
            return false;
        }

        await socket.SendAsync(ResponseBytes, cancellationToken);

        socket.Shutdown(SocketShutdown.Send);

        var drain = new byte[MaxRequestSize];

        while (await socket.ReceiveAsync(drain, cancellationToken) > 0)
        {
        }

        return true;
    }
}
