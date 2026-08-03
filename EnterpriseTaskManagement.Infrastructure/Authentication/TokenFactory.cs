using System.Security.Cryptography;
using System.Text;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.DTOs;
using Microsoft.Extensions.Configuration;

namespace EnterpriseTaskManagement.Infrastructure.Authentication;

public sealed class TokenFactory : ITokenFactory
{
    private readonly IConfiguration _configuration;

    public TokenFactory(
        IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public RefreshTokenResult GenerateRefreshToken(
        Guid userId,
        Guid sessionId,
        string ipAddress)
    {
        var bytes =
            RandomNumberGenerator.GetBytes(64);

        var token =
            Convert.ToBase64String(bytes);

        var hash =
            Hash(token);

        var days =
            int.Parse(
                _configuration["JwtOptions:RefreshTokenExpirationInDays"]!);

        return new RefreshTokenResult(
            token,
            hash,
            DateTime.UtcNow.AddDays(days),
            sessionId);
    }

    public string Hash(string token)
    {
        var bytes =
            SHA256.HashData(
                Encoding.UTF8.GetBytes(token));

        return Convert.ToHexString(bytes);
    }

    public bool Verify(
        string token,
        string tokenHash)
    {
        return Hash(token) == tokenHash;
    }
}