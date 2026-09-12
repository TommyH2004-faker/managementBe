

using System.Security.Claims;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Http;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.Extensions.Configuration;
using RefreshTokenEntity =
    EnterpriseTaskManagement.Domain.Entities.Identity.RefreshToken;

namespace EnterpriseTaskManagement.Application.Features.Auth.Refresh;

public sealed class RefreshCommandHandler
    : IRequestHandler<RefreshTokenCommand, Result<RefreshTokenResponse>>
{
    private readonly IJwtProvider _jwtProvider;
    private readonly ITokenFactory _tokenFactory;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentRequestContext _currentRequestContext;
    private readonly IConfiguration _configuration;

    public RefreshCommandHandler(
        IJwtProvider jwtProvider,
        ITokenFactory tokenFactory,
        IRefreshTokenRepository refreshTokenRepository,
        IUserSessionRepository userSessionRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        ICurrentRequestContext currentRequestContext,
        IConfiguration configuration)
    {
        _jwtProvider = jwtProvider;
        _tokenFactory = tokenFactory;
        _refreshTokenRepository = refreshTokenRepository;
        _userSessionRepository = userSessionRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _currentRequestContext = currentRequestContext;
        _configuration = configuration;
    }

    public async Task<Result<RefreshTokenResponse>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Validate request
        if (string.IsNullOrWhiteSpace(request.AccessToken))
        {
            return Result.Failure<RefreshTokenResponse>(
                new Error(
                    "Auth.InvalidAccessToken",
                    "Access token is required."));
        }

        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return Result.Failure<RefreshTokenResponse>(
                new Error(
                    "Auth.InvalidRefreshToken",
                    "Refresh token is required."));
        }

        // 2. Lấy ClaimsPrincipal từ Access Token
        // Access Token có thể đã hết hạn
        var principal =
            _jwtProvider.GetPrincipalFromExpiredToken(
                request.AccessToken);

        if (principal is null)
        {
            return Result.Failure<RefreshTokenResponse>(
                new Error(
                    "Auth.InvalidAccessToken",
                    "Access token is invalid."));
        }

        // 3. Lấy UserId từ claim "sub"
        var userIdValue =
            principal.FindFirst("sub")?.Value
            ?? principal.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Result.Failure<RefreshTokenResponse>(
                new Error(
                    "Auth.InvalidAccessToken",
                    "User identifier is invalid."));
        }

        // 4. Lấy SessionId từ claim
        var sessionIdValue =
            principal.FindFirst("session_id")?.Value;

        if (!Guid.TryParse(sessionIdValue, out var sessionId))
        {
            return Result.Failure<RefreshTokenResponse>(
                new Error(
                    "Auth.InvalidAccessToken",
                    "Session identifier is invalid."));
        }

        // 5. Hash Raw Refresh Token
        var refreshTokenHash =
            _tokenFactory.Hash(request.RefreshToken);

        // 6. Tìm Refresh Token trong DB
        var currentRefreshToken =
            await _refreshTokenRepository
                .GetByTokenHashAsync(
                    refreshTokenHash,
                    cancellationToken);

        if (currentRefreshToken is null)
        {
            return Result.Failure<RefreshTokenResponse>(
                new Error(
                    "Auth.InvalidRefreshToken",
                    "Refresh token is invalid."));
        }

        // 7. Kiểm tra token thuộc User và Session
        if (currentRefreshToken.UserId != userId)
        {
            return Result.Failure<RefreshTokenResponse>(
                new Error(
                    "Auth.RefreshTokenMismatch",
                    "Refresh token does not belong to this user."));
        }

        if (currentRefreshToken.UserSessionId != sessionId)
        {
            return Result.Failure<RefreshTokenResponse>(
                new Error(
                    "Auth.RefreshTokenMismatch",
                    "Refresh token does not belong to this session."));
        }

        // 8. Kiểm tra Refresh Token còn active
        if (!currentRefreshToken.IsActive)
        {
            return Result.Failure<RefreshTokenResponse>(
                new Error(
                    "Auth.RefreshTokenInactive",
                    "Refresh token is expired or revoked."));
        }

        // 9. Lấy UserSession
        var session =
            await _userSessionRepository.GetByIdAsync(
                sessionId,
                cancellationToken);

        if (session is null)
        {
            return Result.Failure<RefreshTokenResponse>(
                new Error(
                    "Auth.SessionNotFound",
                    "Session not found."));
        }

        // 10. Validate Session
        if (session.UserId != userId)
        {
            return Result.Failure<RefreshTokenResponse>(
                new Error(
                    "Auth.SessionMismatch",
                    "Session does not belong to this user."));
        }

        if (!session.IsActive)
        {
            return Result.Failure<RefreshTokenResponse>(
                new Error(
                    "Auth.SessionInactive",
                    "Session is no longer active."));
        }

        // 11. Load User + Roles + Permissions
        var user =
            await _userRepository
                .GetByIdWithRolesAndPermissionsAsync(
                    userId,
                    cancellationToken);

        if (user is null)
        {
            return Result.Failure<RefreshTokenResponse>(
                UserErrors.NotFound);
        }

        // 12. Lấy Roles
        var roles = user.UserRoles
            .Where(ur => ur.Role is not null)
            .Select(ur => ur.Role)
            .Distinct()
            .ToList();

        // 13. Lấy Permissions
        var permissions = roles
            .SelectMany(role => role.RolePermissions)
            .Where(rp => rp.Permission is not null)
            .Select(rp => rp.Permission)
            .Distinct()
            .ToList();

        // 14. Lấy IP hiện tại
        var ipAddress =
            _currentRequestContext.IpAddress;

        // 15. Sinh Refresh Token mới
        var newRefreshTokenResult =
            _tokenFactory.GenerateRefreshToken(
                user.Id,
                session.Id,
                ipAddress);

        // 16. Tạo RefreshToken Entity mới
        var newRefreshTokenEntityResult =
            RefreshTokenEntity.Create(
                user.Id,
                session.Id,
                newRefreshTokenResult.TokenHash,
                newRefreshTokenResult.ExpiresAt,
                ipAddress);

        if (newRefreshTokenEntityResult.IsFailure)
        {
            return Result.Failure<RefreshTokenResponse>(
                newRefreshTokenEntityResult.Error);
        }

        var newRefreshTokenEntity =
            newRefreshTokenEntityResult.Value;

        // 17. Revoke Refresh Token cũ
        var revokeResult =
            currentRefreshToken.Revoke(
                ipAddress,
                "Refresh token rotated",
                newRefreshTokenEntity.TokenHash);

        if (revokeResult.IsFailure)
        {
            return Result.Failure<RefreshTokenResponse>(
                revokeResult.Error);
        }

        // 18. Cập nhật hoạt động Session
        session.UpdateActivity();

        // 19. Lưu Refresh Token mới
        await _refreshTokenRepository.AddAsync(
            newRefreshTokenEntity,
            cancellationToken);

        // 20. Update Session
        _userSessionRepository.Update(session);

        // 21. Lưu DB
        // currentRefreshToken đã được EF tracking sau khi query.
        // Nếu repository dùng tracking bình thường thì không cần Update().
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        // 22. Sinh Access Token mới
        var accessToken =
            _jwtProvider.GenerateAccessToken(
                user,
                roles,
                permissions,
                session.Id,
                session.SessionToken);

        // 23. Access Token Expiration
        var accessTokenExpMinutes =
            int.Parse(
                _configuration[
                    "JwtOptions:ExpirationInMinutes"]
                ?? "60");

        var accessTokenExpiresAt =
            DateTime.UtcNow.AddMinutes(
                accessTokenExpMinutes);

        // 24. Trả token mới
        return Result.Success(
            new RefreshTokenResponse(
                accessToken,
                accessTokenExpiresAt,
                newRefreshTokenResult.Token));
    }
}