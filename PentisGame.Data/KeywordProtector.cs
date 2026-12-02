using System.Security.Cryptography;
using System.Text;

namespace PentisGame.Data;

/// <summary>
/// Hash + salt pentru parolă. Nu stochează niciodată forma brută.
/// </summary>
public static class KeywordProtector
{
    private const int SaltSize = 16;

    /// <summary>
    /// Generează salt aleator și hash SHA-256(salt + keyword).
    /// </summary>
    public static (string SaltHex, string HashHex) HashKeyword(string keyword)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = ComputeHash(keyword, salt);
        return (Convert.ToHexString(salt), Convert.ToHexString(hash));
    }

    /// <summary>
    /// Verifică dacă <paramref name="keyword"/> corespunde hash-ului salvat.
    /// </summary>
    public static bool Verify(string keyword, string saltHex, string hashHex)
    {
        if (string.IsNullOrWhiteSpace(keyword) ||
            string.IsNullOrWhiteSpace(saltHex) ||
            string.IsNullOrWhiteSpace(hashHex) ||
            saltHex == "-" ||
            hashHex == "-")
        {
            return false;
        }

        try
        {
            var salt = Convert.FromHexString(saltHex);
            var expected = Convert.FromHexString(hashHex);
            var actual = ComputeHash(keyword, salt);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static byte[] ComputeHash(string keyword, byte[] salt)
    {
        var keywordBytes = Encoding.UTF8.GetBytes(keyword);
        var payload = new byte[salt.Length + keywordBytes.Length];
        Buffer.BlockCopy(salt, 0, payload, 0, salt.Length);
        Buffer.BlockCopy(keywordBytes, 0, payload, salt.Length, keywordBytes.Length);
        return SHA256.HashData(payload);
    }
}
