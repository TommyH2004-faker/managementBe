using System.Security.Cryptography;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;

namespace EnterpriseTaskManagement.Infrastructure.Authentication;

public sealed class PasswordHasher : IPasswordHasher
{
    // Chuẩn khuyến nghị OWASP cho PBKDF2-HMAC-SHA256 (chống brute-force bằng GPU)
    private const int Iterations = 600_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize);

        return $"{Iterations}.{Convert.ToHexString(salt)}.{Convert.ToHexString(key)}";
    }

    public bool Verify(string password, string hash)
    {
        if (string.IsNullOrWhiteSpace(hash)) return false;

        var parts = hash.Split('.', 3);
        if (parts.Length != 3) return false;

        if (!int.TryParse(parts[0], out var iterations) || iterations <= 0) return false;

        byte[] salt;
        byte[] key;
        try
        {
            salt = Convert.FromHexString(parts[1]);
            key = Convert.FromHexString(parts[2]);
        }
        catch (FormatException)
        {
            return false;
        }

        var testKey = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            key.Length);

        return CryptographicOperations.FixedTimeEquals(key, testKey);
    }

    public bool NeedsRehash(string hash)
    {
        if (string.IsNullOrWhiteSpace(hash)) return true;

        var parts = hash.Split('.', 3);
        if (parts.Length != 3) return true;

        return !int.TryParse(parts[0], out var iterations) || iterations < Iterations;
    }
}
