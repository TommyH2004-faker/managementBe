using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace EnterpriseTaskManagement.Infrastructure.Authentication;

public sealed class JwtProvider : IJwtProvider
{
    private readonly IConfiguration _configuration;

    public JwtProvider(
        IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string GenerateAccessToken(
        User user,
        IEnumerable<Role> roles,
        IEnumerable<Permission> permissions,
        Guid sessionId , Guid sessionToken)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, user.Username.Value),
            new(JwtRegisteredClaimNames.Email, user.Email.Value),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim("session_id", sessionId.ToString()),     
            new Claim("session_token", sessionToken.ToString()),    
        };

        if (user.EmployeeProfile is not null &&
            !user.EmployeeProfile.IsDeleted &&
            user.EmployeeProfile.IsActive &&
            user.EmployeeProfile.Id != Guid.Empty)
        {
            claims.Add(new Claim(
                "employee_id",
                user.EmployeeProfile.Id.ToString()));
            claims.Add(new Claim(
                "department_id",
                user.EmployeeProfile.DepartmentId.ToString()));
        }

        foreach (var role in roles)
        {
            claims.Add(
                new Claim(
                    ClaimTypes.Role,
                    role.Code.ToString()));
        }

        // Permissions are intentionally NOT embedded into access tokens.
        // Keep JWT small and use server-side checks (Role->Permission) instead.

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(
                _configuration["JwtOptions:SecretKey"]!));

        var credentials =
            new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

        var expires =
            DateTime.UtcNow.AddMinutes(
                int.Parse(
                    _configuration["JwtOptions:ExpirationInMinutes"] ?? "60"));

        var token =
            new JwtSecurityToken(
                issuer: _configuration["JwtOptions:Issuer"],
                audience: _configuration["JwtOptions:Audience"],
                claims: claims,
                expires: expires,
                signingCredentials: credentials);

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }

    public ClaimsPrincipal? GetPrincipalFromExpiredToken(
        string accessToken)
    {
        var validationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,

                ValidateLifetime = false,

                ValidIssuer =
                    _configuration["JwtOptions:Issuer"],

                ValidAudience =
                    _configuration["JwtOptions:Audience"],

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(
                            _configuration["JwtOptions:SecretKey"]!))
            };

        var handler =
            new JwtSecurityTokenHandler();

        try
        {
            var principal =
                handler.ValidateToken(
                    accessToken,
                    validationParameters,
                    out SecurityToken token);

            if (token is not JwtSecurityToken jwt ||
                jwt.Header.Alg != SecurityAlgorithms.HmacSha256)
            {
                return null;
            }

            return principal;
        }
        catch
        {
            return null;
        }
    }
}