using System.Security.Cryptography;
using System.Text;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;

namespace EnterpriseTaskManagement.Infrastructure.Authentication;

public sealed class PasswordHasher : IPasswordHasher
{
    private const int Iterations = 10000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        using var derive = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256);
        var key = derive.GetBytes(KeySize);

        return $"{Iterations}.{Convert.ToHexString(salt)}.{Convert.ToHexString(key)}";
    }

    public bool Verify(string password, string hash)
    {
        if (string.IsNullOrWhiteSpace(hash)) return false;

        var parts = hash.Split('.', 3);
        if (parts.Length != 3) return false;

        if (!int.TryParse(parts[0], out var iterations)) return false;

        var salt = Convert.FromHexString(parts[1]);
        var key = Convert.FromHexString(parts[2]);

        using var derive = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256);
        var testKey = derive.GetBytes(key.Length);

        return CryptographicOperations.FixedTimeEquals(key, testKey);
    }
}
