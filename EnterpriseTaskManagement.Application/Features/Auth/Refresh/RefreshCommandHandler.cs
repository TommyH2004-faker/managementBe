using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using Microsoft.Extensions.Configuration;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using MediatR;
using System.Linq;

namespace EnterpriseTaskManagement.Application.Features.Auth.Refresh;

public class RefreshCommandHandler : IRequestHandler<RefreshCommand, Result<EnterpriseTaskManagement.Application.Features.Auth.Login.LoginResponse>>
{
    private readonly ITokenFactory _tokenFactory;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUserRepository _userRepository;
    private readonly IJwtProvider _jwtProvider;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfiguration _configuration;

    public RefreshCommandHandler(
        ITokenFactory tokenFactory,
        IRefreshTokenRepository refreshTokenRepository,
        IUserRepository userRepository,
        IJwtProvider jwtProvider,
        IUnitOfWork unitOfWork,
        IConfiguration configuration)
    {
        _tokenFactory = tokenFactory;
        _refreshTokenRepository = refreshTokenRepository;
        _userRepository = userRepository;
        _jwtProvider = jwtProvider;
        _unitOfWork = unitOfWork;
        _configuration = configuration;
    }

    public async Task<Result<EnterpriseTaskManagement.Application.Features.Auth.Login.LoginResponse>> Handle(RefreshCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RawRefreshToken))
            return Result.Failure<EnterpriseTaskManagement.Application.Features.Auth.Login.LoginResponse>(new Error("Auth.InvalidToken", "Refresh token missing"));

        if (string.IsNullOrWhiteSpace(request.XsrfHeader))
            return Result.Failure<EnterpriseTaskManagement.Application.Features.Auth.Login.LoginResponse>(new Error("Auth.InvalidToken", "XSRF header missing"));

        // Here controller should have validated that XSRF cookie equals header; handler trusts the header value but still proceeds.
        var tokenHash = _tokenFactory.Hash(request.RawRefreshToken);
        var stored = await _refreshTokenRepository.GetByTokenAsync(tokenHash, cancellationToken);
        if (stored is null || !stored.IsActive)
            return Result.Failure<EnterpriseTaskManagement.Application.Features.Auth.Login.LoginResponse>(new Error("Auth.InvalidToken", "Refresh token invalid or revoked"));

        var user = await _userRepository.GetByIdAsync(stored.UserId, cancellationToken);
        if (user is null)
            return Result.Failure<EnterpriseTaskManagement.Application.Features.Auth.Login.LoginResponse>(new Error("Auth.InvalidToken", "User not found"));

        // Rotate
        var newRefresh = _tokenFactory.GenerateRefreshToken(user.Id, stored.UserSessionId, request.IpAddress);
        var revokeResult = stored.Revoke(request.IpAddress, "rotated", newRefresh.TokenHash);
        await _refreshTokenRepository.UpdateAsync(stored, cancellationToken);

        var newRefreshEntity = RefreshToken.Create(user.Id, stored.UserSessionId, newRefresh.TokenHash, newRefresh.ExpiresAt, request.IpAddress);
        if (newRefreshEntity.IsFailure)
            return Result.Failure<EnterpriseTaskManagement.Application.Features.Auth.Login.LoginResponse>(new Error("Auth.Error", "Failed to create new refresh token"));

        await _refreshTokenRepository.AddAsync(newRefreshEntity.Value, cancellationToken);

        // Issue new access token
        var roles = user.UserRoles.Where(ur => !ur.IsExpired).Select(ur => ur.Role).ToList();
        var permissions = roles.SelectMany(r => r.RolePermissions).Select(rp => rp.Permission).Distinct().ToList();

        var roleCodes = roles
            .Select(role => role.Code.ToString())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var permissionCodes = permissions
            .Select(permission => permission.Code.ToString())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var accessToken = _jwtProvider.GenerateAccessToken(user, roles, permissions);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var accessTokenExpMinutes = int.Parse(_configuration["JwtOptions:ExpirationInMinutes"] ?? "60");
        var accessTokenExpiresAt = DateTime.UtcNow.AddMinutes(accessTokenExpMinutes);

        var antiCsrfBytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(16);
        var antiCsrf = Convert.ToBase64String(antiCsrfBytes);

        var response = new EnterpriseTaskManagement.Application.Features.Auth.Login.LoginResponse(
            accessToken,
            accessTokenExpiresAt,
            antiCsrf,
            stored.UserSessionId,
            roleCodes,
            permissionCodes,
            newRefresh.Token);

        return Result.Success(response);
    }
}
