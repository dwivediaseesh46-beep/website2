using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Savior.BuildingBlocks.Security;

public static class ScryptKdf
{
    public static byte[] DeriveKey(byte[] password, byte[] salt, int n, int r, int p, int dkLen)
    {
        var blockSize = 128 * r;
        var b = Pbkdf2Sha256(password, salt, 1, p * blockSize);
        var v = new uint[n * 32 * r];

        for (var i = 0; i < p; i++)
        {
            var words = SpanFromBytes(b, i * blockSize, blockSize);
            Romix(words, v, n, r);
            SpanToBytes(b, i * blockSize, blockSize, words.ToArray());
        }
        return Pbkdf2Sha256(password, b, 1, dkLen);
    }

    private static void Romix(Span<uint> blockWords, uint[] v, int n, int r)
    {
        var blockWordsCount = 32 * r;
        var x = blockWords;
        for (var i = 0; i < n; i++)
        {
            x.CopyTo(v.AsSpan(i * blockWordsCount, blockWordsCount));
            BlockMix(x, r);
        }
        for (var i = 0; i < n; i++)
        {
            var j = (int)(x[(2 * r - 1) * 16] % (uint)n);
            for (var k = 0; k < blockWordsCount; k++)
                x[k] ^= v[j * blockWordsCount + k];
            BlockMix(x, r);
        }
    }

    private static void BlockMix(Span<uint> b, int r)
    {
        var x = new uint[16];
        b.Slice((2 * r - 1) * 16, 16).CopyTo(x);
        var y = new uint[32 * r];
        for (var i = 0; i < 2 * r; i++)
        {
            for (var j = 0; j < 16; j++) x[j] ^= b[i * 16 + j];
            Salsa20_8(x);
            x.CopyTo(y.AsSpan(i * 16, 16));
        }
        var result = new uint[32 * r];
        for (var i = 0; i < r; i++)
        {
            y.AsSpan((2 * i) * 16, 16).CopyTo(result.AsSpan(i * 16, 16));
            y.AsSpan((2 * i + 1) * 16, 16).CopyTo(result.AsSpan((i + r) * 16, 16));
        }
        result.CopyTo(b);
    }

    private static void Salsa20_8(uint[] x)
    {
        var orig = (uint[])x.Clone();
        for (var round = 0; round < 8; round += 2)
        {
            x[4] ^= RotateLeft(x[0] + x[12], 7);
            x[8] ^= RotateLeft(x[4] + x[0], 9);
            x[12] ^= RotateLeft(x[8] + x[4], 13);
            x[0] ^= RotateLeft(x[12] + x[8], 18);
            x[9] ^= RotateLeft(x[5] + x[1], 7);
            x[13] ^= RotateLeft(x[9] + x[5], 9);
            x[1] ^= RotateLeft(x[13] + x[9], 13);
            x[5] ^= RotateLeft(x[1] + x[13], 18);
            x[14] ^= RotateLeft(x[10] + x[6], 7);
            x[2] ^= RotateLeft(x[14] + x[10], 9);
            x[6] ^= RotateLeft(x[2] + x[14], 13);
            x[10] ^= RotateLeft(x[6] + x[2], 18);
            x[3] ^= RotateLeft(x[15] + x[11], 7);
            x[7] ^= RotateLeft(x[3] + x[15], 9);
            x[11] ^= RotateLeft(x[7] + x[3], 13);
            x[15] ^= RotateLeft(x[11] + x[7], 18);

            x[1] ^= RotateLeft(x[0] + x[3], 7);
            x[2] ^= RotateLeft(x[1] + x[0], 9);
            x[3] ^= RotateLeft(x[2] + x[1], 13);
            x[0] ^= RotateLeft(x[3] + x[2], 18);
            x[6] ^= RotateLeft(x[5] + x[4], 7);
            x[7] ^= RotateLeft(x[6] + x[5], 9);
            x[4] ^= RotateLeft(x[7] + x[6], 13);
            x[5] ^= RotateLeft(x[4] + x[7], 18);
            x[11] ^= RotateLeft(x[10] + x[9], 7);
            x[8] ^= RotateLeft(x[11] + x[10], 9);
            x[9] ^= RotateLeft(x[8] + x[11], 13);
            x[10] ^= RotateLeft(x[9] + x[8], 18);
            x[12] ^= RotateLeft(x[15] + x[14], 7);
            x[13] ^= RotateLeft(x[12] + x[15], 9);
            x[14] ^= RotateLeft(x[13] + x[12], 13);
            x[15] ^= RotateLeft(x[14] + x[13], 18);
        }
        for (var i = 0; i < 16; i++) x[i] += orig[i];
    }

    private static uint RotateLeft(uint value, int bits) => (value << bits) | (value >> (32 - bits));

    private static byte[] Pbkdf2Sha256(byte[] password, byte[] salt, int iterations, int dkLen)
    {
        using var hmac = new HMACSHA256(password);
        var result = new byte[dkLen];
        var block = new byte[salt.Length + 4];
        salt.CopyTo(block, 0);
        var offset = 0;
        var blockIndex = 1;
        while (offset < dkLen)
        {
            BinaryPrimitives.WriteUInt32BigEndian(block.AsSpan(salt.Length), (uint)blockIndex);
            var u = hmac.ComputeHash(block);
            var t = (byte[])u.Clone();
            for (var i = 1; i < iterations; i++)
            {
                u = hmac.ComputeHash(u);
                for (var j = 0; j < t.Length; j++) t[j] ^= u[j];
            }
            var take = Math.Min(t.Length, dkLen - offset);
            t.CopyTo(result, offset);
            offset += take;
            blockIndex++;
        }
        return result;
    }

    private static Span<uint> SpanFromBytes(byte[] bytes, int offset, int length)
    {
        var words = new uint[length / 4];
        for (var i = 0; i < words.Length; i++)
            words[i] = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset + i * 4));
        return words;
    }

    private static void SpanToBytes(byte[] bytes, int offset, int length, uint[] words)
    {
        for (var i = 0; i < length / 4; i++)
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(offset + i * 4), words[i]);
    }

    public static string RandomHex(int byteCount)
    {
        var bytes = RandomNumberGenerator.GetBytes(byteCount);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static string HashPassword(string password)
    {
        var salt = RandomHex(16);
        var dk = DeriveKey(Encoding.UTF8.GetBytes(password), Encoding.UTF8.GetBytes(salt), 1 << 14, 8, 1, 64);
        return salt + ":" + Convert.ToHexString(dk).ToLowerInvariant();
    }

    public static bool VerifyPassword(string password, string storedHash)
    {
        var parts = storedHash.Split(':');
        if (parts.Length != 2) return false;
        byte[] expected;
        try { expected = Convert.FromHexString(parts[1]); }
        catch { return false; }
        var dk = DeriveKey(Encoding.UTF8.GetBytes(password), Encoding.UTF8.GetBytes(parts[0]), 1 << 14, 8, 1, 64);
        return dk.Length == expected.Length && CryptographicOperations.FixedTimeEquals(dk, expected);
    }

    public static string HashSessionToken(string token)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
