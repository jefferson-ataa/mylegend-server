namespace Game.Network.Protocol;

// Stream cipher from ByteSocket.as:177 / PackageIn.as:41. One key per direction; the key state
// evolves from the previous ciphertext byte and persists across packets, so a single byte handled
// out of order desynchronises the whole connection.
public sealed class StreamCipher
{
    public const int KeySize = 8;

    private static readonly byte[] DefaultKeyBytes = [174, 191, 86, 120, 171, 205, 239, 241];

    private readonly byte[] _key = new byte[KeySize];

    public StreamCipher() => Reset();

    public StreamCipher(ReadOnlySpan<byte> key) => SetKey(key);

    public static ReadOnlySpan<byte> DefaultKey => DefaultKeyBytes;

    public StreamCipher Clone()
    {
        var clone = new StreamCipher();

        _key.CopyTo(clone._key.AsSpan());

        return clone;
    }

    public void Reset() => DefaultKeyBytes.CopyTo(_key.AsSpan());

    public void SetKey(ReadOnlySpan<byte> key)
    {
        if (key.Length != KeySize)
        {
            throw new ArgumentException($"Key must be exactly {KeySize} bytes long", nameof(key));
        }

        key.CopyTo(_key);
    }

    // c[0] = p[0] ^ K[0];  K[i%8] = (K[i%8] + c[i-1]) ^ i;  c[i] = (p[i] ^ K[i%8]) + c[i-1]
    public void Encrypt(ReadOnlySpan<byte> plain, Span<byte> cipher)
    {
        if (plain.IsEmpty)
        {
            return;
        }

        unchecked
        {
            var previous = (byte)(plain[0] ^ _key[0]);

            cipher[0] = previous;

            for (var i = 1; i < plain.Length; i++)
            {
                var slot = i % KeySize;

                _key[slot] = (byte)((_key[slot] + previous) ^ i);
                previous = (byte)((plain[i] ^ _key[slot]) + previous);

                cipher[i] = previous;
            }
        }
    }

    // p[0] = c[0] ^ K[0];  K[i%8] = (K[i%8] + c[i-1]) ^ i;  p[i] = (c[i] - c[i-1]) ^ K[i%8]
    public void Decrypt(ReadOnlySpan<byte> cipher, Span<byte> plain)
    {
        if (cipher.IsEmpty)
        {
            return;
        }

        unchecked
        {
            // Held in a local so the two spans may overlap: reading cipher[i-1] after writing
            // plain[i-1] would otherwise pick up the plaintext byte.
            var previous = cipher[0];

            plain[0] = (byte)(previous ^ _key[0]);

            for (var i = 1; i < cipher.Length; i++)
            {
                var slot = i % KeySize;
                var current = cipher[i];

                _key[slot] = (byte)((_key[slot] + previous) ^ i);
                plain[i] = (byte)((current - previous) ^ _key[slot]);

                previous = current;
            }
        }
    }
}
