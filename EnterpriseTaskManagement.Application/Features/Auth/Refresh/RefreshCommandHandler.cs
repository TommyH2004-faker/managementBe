using System.Collections.Concurrent;
using System.Security.Claims;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Http;
using EnterpriseTaskManagement.Application.Abstractions.Logging;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Configuration;
using RefreshTokenEntity =
    EnterpriseTaskManagement.Domain.Entities.Identity.RefreshToken;

namespace EnterpriseTaskManagement.Application.Features.Auth.Refresh;

public sealed class RefreshCommandHandler
    : IRequestHandler<RefreshTokenCommand, Result<RefreshTokenResponse>>
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> RotationLocks = new();

    private readonly IJwtProvider _jwtProvider;
    private readonly ITokenFactory _tokenFactory;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentRequestContext _currentRequestContext;
    private readonly IConfiguration _configuration;
    private readonly IAuditLogger? _auditLogger;
    private readonly IPermissionChecker? _permissionChecker;

    public RefreshCommandHandler(
        IJwtProvider jwtProvider,
        ITokenFactory tokenFactory,
        IRefreshTokenRepository refreshTokenRepository,
        IUserSessionRepository userSessionRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        ICurrentRequestContext currentRequestContext,
        IConfiguration configuration,
        IAuditLogger? auditLogger = null,
        IPermissionChecker? permissionChecker = null)
    {
        _jwtProvider = jwtProvider;
        _tokenFactory = tokenFactory;
        _refreshTokenRepository = refreshTokenRepository;
        _userSessionRepository = userSessionRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _currentRequestContext = currentRequestContext;
        _configuration = configuration;
        _auditLogger = auditLogger;
        _permissionChecker = permissionChecker;
    }

    public async Task<Result<RefreshTokenResponse>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Validate Refresh Token từ HttpOnly Cookie
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return Result.Failure<RefreshTokenResponse>(
                new Error(
                    "Auth.InvalidRefreshToken",
                    "Refresh token is required.",
                    ErrorType.Authentication));
        }

        var refreshTokenHash = _tokenFactory.Hash(request.RefreshToken);
        var ipAddress = string.IsNullOrWhiteSpace(_currentRequestContext.IpAddress)
            ? "unknown"
            : _currentRequestContext.IpAddress;

        // Tuần tự hóa các request đồng thời dùng cùng một RefreshToken để đảm bảo single-use rotation
        var tokenLock = RotationLocks.GetOrAdd(refreshTokenHash, static _ => new SemaphoreSlim(1, 1));
        await tokenLock.WaitAsync(cancellationToken);

        try
        {
            // 2. Tìm Refresh Token trong DB theo SHA-256 hash
            var currentRefreshToken = await _refreshTokenRepository.GetByTokenHashAsync(
                refreshTokenHash,
                cancellationToken);

            if (currentRefreshToken is null)
            {
                return Result.Failure<RefreshTokenResponse>(
                    new Error(
                        "Auth.InvalidRefreshToken",
                        "Refresh token is invalid.",
                        ErrorType.Authentication));
            }

            // 3. Nếu client có gửi kèm AccessToken cũ thì đối chiếu thêm chữ ký và định danh
            if (!string.IsNullOrWhiteSpace(request.AccessToken))
            {
                var principal = _jwtProvider.GetPrincipalFromExpiredToken(request.AccessToken);
                if (principal is null)
                {
                    return Result.Failure<RefreshTokenResponse>(
                        new Error(
                            "Auth.InvalidAccessToken",
                            "Access token is invalid.",
                            ErrorType.Authentication));
                }

                var subValue = principal.FindFirst("sub")?.Value
                               ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var sessionClaimValue = principal.FindFirst("session_id")?.Value;

                if (!Guid.TryParse(subValue, out var tokenUserId) ||
                    tokenUserId != currentRefreshToken.UserId ||
                    !Guid.TryParse(sessionClaimValue, out var tokenSessionId) ||
                    tokenSessionId != currentRefreshToken.UserSessionId)
                {
                    return Result.Failure<RefreshTokenResponse>(
                        new Error(
                            "Auth.RefreshTokenMismatch",
                            "Refresh token does not match access token claims.",
                            ErrorType.Authentication));
                }
            }

            var userId = currentRefreshToken.UserId;
            var sessionId = currentRefreshToken.UserSessionId;
            var tokenToRotate = currentRefreshToken;

            // 4. Phát hiện Reuse / Replay (có hỗ trợ Grace Window cho trường hợp vừa rotate nhưng tab/request chưa kịp nhận cookie mới)
            if (currentRefreshToken.IsRevoked)
            {
                var graceSeconds = int.TryParse(_configuration["Security:RefreshReuseGraceSeconds"], out var parsedGrace) && parsedGrace >= 0
                    ? parsedGrace
                    : 10;

                RefreshTokenEntity? activeReplacementToken = null;

                if (graceSeconds > 0 &&
                    !string.IsNullOrWhiteSpace(currentRefreshToken.ReplacedByTokenHash) &&
                    currentRefreshToken.RevokedAt.HasValue)
                {
                    var elapsedSeconds = (DateTime.UtcNow - currentRefreshToken.RevokedAt.Value).TotalSeconds;
                    if (elapsedSeconds <= graceSeconds)
                    {
                        var candidate = await _refreshTokenRepository.GetByTokenHashAsync(
                            currentRefreshToken.ReplacedByTokenHash,
                            cancellationToken);

                        if (candidate is not null &&
                            candidate.IsActive &&
                            candidate.UserId == userId &&
                            candidate.UserSessionId == sessionId)
                        {
                            activeReplacementToken = candidate;
                        }
                    }
                }

                if (activeReplacementToken is not null)
                {
                    // Trong grace window và token thay thế chưa bị dùng/revoke -> rotate tiếp từ token thay thế
                    tokenToRotate = activeReplacementToken;
                }
                else
                {
                    var compromisedSession = currentRefreshToken.UserSession
                        ?? await _userSessionRepository.GetByIdAsync(sessionId, cancellationToken);

                    if (compromisedSession is not null && !compromisedSession.IsRevoked)
                    {
                        compromisedSession.Revoke("Refresh token reuse detected");
                        _userSessionRepository.Update(compromisedSession);
                    }

                    var activeSessionTokens = await _refreshTokenRepository.GetActiveBySessionIdAsync(
                        sessionId,
                        cancellationToken);

                    foreach (var activeToken in activeSessionTokens)
                    {
                        activeToken.Revoke(ipAddress, "Revoked due to refresh token reuse");
                        _refreshTokenRepository.Update(activeToken);
                    }

                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    if (_auditLogger is not null)
                    {
                        await _auditLogger.LogAsync(
                            "REFRESH_TOKEN_REUSE_DETECTED",
                            $"Detected reuse of revoked refresh token on session {sessionId}",
                            ipAddress,
                            userId);
                    }

                    return Result.Failure<RefreshTokenResponse>(
                        new Error(
                            "Auth.RefreshTokenReuse",
                            "Refresh token has already been used or revoked.",
                            ErrorType.Authentication));
                }
            }

            // 5. Kiểm tra hạn Refresh Token sẽ dùng để rotate
            if (tokenToRotate.IsExpired)
            {
                return Result.Failure<RefreshTokenResponse>(
                    new Error(
                        "Auth.RefreshTokenExpired",
                        "Refresh token has expired.",
                        ErrorType.Authentication));
            }

            // 6. Kiểm tra UserSession gắn với Refresh Token
            var session = currentRefreshToken.UserSession
                ?? await _userSessionRepository.GetByIdAsync(sessionId, cancellationToken);

            if (session is null)
            {
                return Result.Failure<RefreshTokenResponse>(
                    new Error(
                        "Auth.SessionNotFound",
                        "Session not found.",
                        ErrorType.Authentication));
            }

            if (session.UserId != userId)
            {
                return Result.Failure<RefreshTokenResponse>(
                    new Error(
                        "Auth.SessionMismatch",
                        "Session does not belong to this user.",
                        ErrorType.Authentication));
            }

            if (!session.IsActive)
            {
                return Result.Failure<RefreshTokenResponse>(
                    new Error(
                        "Auth.SessionInactive",
                        "Session is no longer active.",
                        ErrorType.Authentication));
            }

            // 7. Load User (kèm EmployeeProfile, Roles, Permissions) & kiểm tra trạng thái tài khoản
            var user = await _userRepository.GetByIdWithRolesAndPermissionsAsync(
                userId,
                cancellationToken);

            if (user is null)
            {
                session.Revoke("User not found during token refresh");
                _userSessionRepository.Update(session);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return Result.Failure<RefreshTokenResponse>(
                    new Error(
                        UserErrors.NotFound.Code,
                        UserErrors.NotFound.Description,
                        ErrorType.Authentication));
            }

            var canLoginResult = user.CanLogin();
            if (canLoginResult.IsFailure)
            {
                session.Revoke($"User cannot refresh session: {canLoginResult.Error.Code}");
                _userSessionRepository.Update(session);

                var activeTokens = await _refreshTokenRepository.GetActiveBySessionIdAsync(
                    session.Id,
                    cancellationToken);
                foreach (var token in activeTokens)
                {
                    token.Revoke(ipAddress, $"User status invalid: {canLoginResult.Error.Code}");
                    _refreshTokenRepository.Update(token);
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return Result.Failure<RefreshTokenResponse>(
                    new Error(
                        canLoginResult.Error.Code,
                        canLoginResult.Error.Description,
                        ErrorType.Authentication));
            }

            // 8. Trích xuất Roles & Permissions mới nhất
            var roles = user.UserRoles
                .Where(ur => ur.Role is not null)
                .Select(ur => ur.Role)
                .Distinct()
                .ToList();

            var permissions = roles
                .SelectMany(role => role.RolePermissions)
                .Where(rp => rp.Permission is not null)
                .Select(rp => rp.Permission)
                .Distinct()
                .ToList();

            var roleCodes = roles
                .Select(role => role.Code.ToString())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var contextualPerms = _permissionChecker is not null
                ? await _permissionChecker.GetContextualPermissionsAsync(user.Id, cancellationToken)
                : Array.Empty<string>();

            var permissionCodes = permissions
                .Select(permission => permission.Code.ToString())
                .Concat(contextualPerms)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            // 9. Sinh Refresh Token mới & thực hiện Rotation
            var newRefreshTokenResult = _tokenFactory.GenerateRefreshToken(
                user.Id,
                session.Id,
                ipAddress);

            var newRefreshTokenEntityResult = RefreshTokenEntity.Create(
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

            var newRefreshTokenEntity = newRefreshTokenEntityResult.Value;

            var revokeResult = tokenToRotate.Revoke(
                ipAddress,
                "Refresh token rotated",
                newRefreshTokenEntity.TokenHash);

            if (revokeResult.IsFailure)
            {
                return Result.Failure<RefreshTokenResponse>(
                    revokeResult.Error);
            }

            session.UpdateActivity();

            _refreshTokenRepository.Update(tokenToRotate);
            await _refreshTokenRepository.AddAsync(newRefreshTokenEntity, cancellationToken);
            _userSessionRepository.Update(session);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // 10. Sinh Access Token mới (Users.Id cho sub, EmployeeProfiles.Id cho employee_id nếu có)
            var accessToken = _jwtProvider.GenerateAccessToken(
                user,
                roles,
                permissions,
                session.Id,
                session.SessionToken);

            var accessTokenExpMinutes = int.Parse(
                _configuration["JwtOptions:ExpirationInMinutes"] ?? "60");
            var accessTokenExpiresAt = DateTime.UtcNow.AddMinutes(accessTokenExpMinutes);

            return Result.Success(
                new RefreshTokenResponse(
                    accessToken,
                    accessTokenExpiresAt,
                    newRefreshTokenResult.Token,
                    roleCodes,
                    permissionCodes,
                    user.PasswordHash.MustChangePassword));
        }
        finally
        {
            tokenLock.Release();
            if (tokenLock.CurrentCount == 1)
            {
                RotationLocks.TryRemove(
                    new KeyValuePair<string, SemaphoreSlim>(refreshTokenHash, tokenLock));
            }
        }
    }
}
