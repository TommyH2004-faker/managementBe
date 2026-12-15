
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Http;
using EnterpriseTaskManagement.Application.Abstractions.Logging;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using MediatR;
using Microsoft.Extensions.Configuration;
using System.Linq;

namespace EnterpriseTaskManagement.Application.Features.Auth.Login;

public class LoginCommandHandler : IRequestHandler<LoginCommand, Result<LoginResponse>>
{
    // UserAgent không giới hạn độ dài trong cột nhưng có index B-tree;
    // cắt để tránh lỗi "index row size exceeds maximum".
    private const int MaxUserAgentLength = 500;
    private const int MaxLoggedUsernameLength = 100;

    private readonly IUserRepository _userRepository;
    private readonly ILoginHistoryRepository _loginHistoryRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtProvider _jwtProvider;
    private readonly ITokenFactory _tokenFactory;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfiguration _configuration;
    private readonly IAuditLogger _auditLogger;
    private readonly ICurrentRequestContext _currentRequestContext;
    private readonly IUserSessionRepository? _userSessionRepository;
    private readonly IPermissionChecker? _permissionChecker;

    public LoginCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtProvider jwtProvider,
        ITokenFactory tokenFactory,
        IUnitOfWork unitOfWork,
        IConfiguration configuration,
        ICurrentRequestContext currentRequestContext,
        ILoginHistoryRepository loginHistoryRepository,
        IAuditLogger auditLogger,
        IUserSessionRepository? userSessionRepository = null,
        IPermissionChecker? permissionChecker = null)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _loginHistoryRepository = loginHistoryRepository;
        _jwtProvider = jwtProvider;
        _tokenFactory = tokenFactory;
        _unitOfWork = unitOfWork;
        _configuration = configuration;
        _auditLogger = auditLogger;
        _currentRequestContext = currentRequestContext;
        _userSessionRepository = userSessionRepository;
        _permissionChecker = permissionChecker;
    }

    public async Task<Result<LoginResponse>> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var ipAddress = _currentRequestContext.IpAddress;
        var userAgent = _currentRequestContext.UserAgent;

        // 1. Tìm user
        var user = await _userRepository.GetByUsernameWithRolesAndPermissionsAsync(
            request.Username,
            cancellationToken);

        if (user is null)
        {
            // Không có UserId nên không ghi LoginHistory (entity yêu cầu UserId hợp lệ).
            var safeUsername = request.Username is { Length: > MaxLoggedUsernameLength }
                ? request.Username[..MaxLoggedUsernameLength]
                : request.Username;

            await _auditLogger.LogAsync(
                "LOGIN_FAILED_NOT_FOUND",
                $"Login attempt for non-existent user: {safeUsername}",
                ipAddress,
                null);

            return Result.Failure<LoginResponse>(UserErrors.InvalidCredentials);
        }

        // 2. Kiểm tra điều kiện đăng nhập
        var hadExpiredTempLockout =
            (user.LockoutEnd.HasValue && DateTime.UtcNow >= user.LockoutEnd.Value) ||
            (user.LockedUntil.HasValue && DateTime.UtcNow >= user.LockedUntil.Value);

        var canLoginResult = user.CanLogin();
        if (canLoginResult.IsFailure)
        {
            if (hadExpiredTempLockout)
            {
                await _userRepository.UpdateAsync(user, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            await _auditLogger.LogAsync(
                $"LOGIN_FAILED_{canLoginResult.Error.Code.Replace(".", "_").ToUpper()}",
                $"Login failed for user: {user.Id} - Reason: {canLoginResult.Error.Description}",
                ipAddress,
                user.Id);

            await TryRecordLoginHistoryAsync(
                user.Id, null, ipAddress, userAgent,
                isSuccess: false,
                failureReason: canLoginResult.Error.Code);

            return Result.Failure<LoginResponse>(canLoginResult.Error);
        }

        // 3. Xác thực Password
        bool isPasswordValid = _passwordHasher.Verify(request.Password, user.PasswordHash.Hash);

        if (!isPasswordValid)
        {
            var maxFailedAttempts = int.TryParse(_configuration["Security:MaxFailedLoginAttempts"], out var parsedMax) && parsedMax > 0
                ? parsedMax
                : 5;
            var lockoutMinutes = int.TryParse(_configuration["Security:LockoutDurationMinutes"], out var parsedMins) && parsedMins > 0
                ? parsedMins
                : 1;

            user.RecordFailedLogin(maxFailedAttempts, lockoutMinutes);
            await _userRepository.UpdateAsync(user, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _auditLogger.LogAsync(
                "LOGIN_FAILED_WRONG_PASSWORD",
                $"Failed login - wrong password (attempt #{user.FailedLoginCount}): {user.Id}",
                ipAddress,
                user.Id);

            await TryRecordLoginHistoryAsync(
                user.Id, null, ipAddress, userAgent,
                isSuccess: false,
                failureReason: "INVALID_PASSWORD");

            return Result.Failure<LoginResponse>(UserErrors.InvalidCredentials);
        }

        // 4. Ghi nhận Successful Login
        var loginStateResult = user.RecordSuccessfulLogin();
        if (loginStateResult.IsFailure)
        {
            return Result.Failure<LoginResponse>(loginStateResult.Error);
        }

        // 4b. Auto-Rehash mật khẩu cũ (10.000 vòng -> 600.000 vòng) minh bạch khi đăng nhập
        if (_passwordHasher.NeedsRehash(user.PasswordHash.Hash))
        {
            var upgradedHash = _passwordHasher.Hash(request.Password);
            user.UpgradePasswordHash(upgradedHash);
            await _userRepository.UpdateAsync(user, cancellationToken);
        }

        // 5. Trích xuất Roles & Permissions
        var roles = user.UserRoles
            .Where(ur => ur.Id != Guid.Empty)
            .Select(ur => ur.Role)
            .ToList();

        var permissions = roles
            .SelectMany(r => r.RolePermissions)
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

        // 6. Tạo UserSession TRƯỚC (để có sessionId + sessionToken)
        var refreshTokenExpDays = int.Parse(_configuration["JwtOptions:RefreshTokenExpirationInDays"] ?? "7");
        var sessionExpiresAt = DateTime.UtcNow.AddDays(refreshTokenExpDays);

        var sessionToken = Guid.NewGuid();

        var sessionResult = UserSession.Create(
            user.Id,
            sessionToken,
            userAgent: userAgent,
            ipAddress: ipAddress,
            expiredAt: sessionExpiresAt);

        if (sessionResult.IsFailure)
            return Result.Failure<LoginResponse>(sessionResult.Error);

        var session = sessionResult.Value;

        // Quản lý số lượng Session đồng thời của User qua IUserSessionRepository (Revoke thay vì Remove)
        var maxSessionsPerUser = int.TryParse(_configuration["Security:MaxSessionsPerUser"], out var parsedMaxSessions) && parsedMaxSessions > 0
            ? parsedMaxSessions
            : 5;

        if (_userSessionRepository is not null)
        {
            var activeCount = await _userSessionRepository.CountActiveSessionsByUserIdAsync(
                user.Id,
                cancellationToken);

            if (activeCount >= maxSessionsPerUser)
            {
                if (activeCount == maxSessionsPerUser)
                {
                    var oldestSession = await _userSessionRepository.GetOldestActiveSessionByUserIdAsync(
                        user.Id,
                        cancellationToken);

                    if (oldestSession is not null)
                    {
                        oldestSession.Revoke("Maximum concurrent sessions reached");
                        _userSessionRepository.Update(oldestSession);
                    }
                }
                else
                {
                    var excessCount = activeCount - maxSessionsPerUser + 1;
                    var oldestSessions = (await _userSessionRepository.GetAllActiveSessionsByUserIdAsync(
                            user.Id,
                            cancellationToken))
                        .OrderBy(s => s.CreatedAt)
                        .Take(excessCount);

                    foreach (var oldSession in oldestSessions)
                    {
                        oldSession.Revoke("Maximum concurrent sessions reached");
                        _userSessionRepository.Update(oldSession);
                    }
                }
            }

            await _userSessionRepository.AddAsync(session, cancellationToken);
        }
        else
        {
            user.AddSession(session, maxSessionsPerUser);
        }

        // 7. Sinh Access Token
        string accessToken = _jwtProvider.GenerateAccessToken(
            user,
            roles,
            permissions,
            session.Id,
            sessionToken);

        // 8. Sinh Refresh Token
        var refreshTokenResult = _tokenFactory.GenerateRefreshToken(
            user.Id,
            session.Id,
            ipAddress);

        // 9. Tạo RefreshToken Entity
        var refreshTokenEntityResult = Domain.Entities.Identity.RefreshToken.Create(
            user.Id,
            session.Id,
            refreshTokenResult.TokenHash,
            refreshTokenResult.ExpiresAt,
            ipAddress);

        if (refreshTokenEntityResult.IsFailure)
            return Result.Failure<LoginResponse>(refreshTokenEntityResult.Error);

        var refreshTokenEntity = refreshTokenEntityResult.Value;

        if (session.RefreshTokens is null)
            return Result.Failure<LoginResponse>(new Error("Auth.Error", "Session refresh tokens collection is null"));

        session.RefreshTokens.Add(refreshTokenEntity);

        // 10. Lưu thay đổi
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            await _auditLogger.LogAsync(
                "LOGIN_FAILED_DB_ERROR",
                $"Database error during login: {ex.Message}",
                ipAddress,
                user.Id);

            return Result.Failure<LoginResponse>(
                new Error("Auth.Error", "An error occurred during login. Please try again."));
        }

        // 10b. Session đã commit -> ghi LoginHistory (lỗi ở đây không làm hỏng login)
        await TryRecordLoginHistoryAsync(
            user.Id, session.Id, ipAddress, userAgent,
            isSuccess: true,
            failureReason: null);

        // 11. Tạo Anti-CSRF Token
        var antiCsrfBytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(16);
        var antiCsrf = Convert.ToBase64String(antiCsrfBytes);

        // Log successful login
        await _auditLogger.LogAsync(
            "LOGIN_SUCCESS",
            $"User {user.Username} logged in successfully",
            ipAddress,
            user.Id);

        // 12. Trả về Response
        var accessTokenExpMinutes = int.Parse(_configuration["JwtOptions:ExpirationInMinutes"] ?? "60");
        var accessTokenExpiresAt = DateTime.UtcNow.AddMinutes(accessTokenExpMinutes);

        return Result.Success(new LoginResponse(
            accessToken,
            accessTokenExpiresAt,
            antiCsrf,
            roleCodes,
            permissionCodes,
            refreshTokenResult.Token,
            user.PasswordHash.MustChangePassword));
    }

    /// <summary>
    /// Ghi LoginHistory theo kiểu "best effort": mọi lỗi đều được nuốt và ghi log kỹ thuật,
    /// không bao giờ làm thay đổi kết quả xác thực.
    /// Chỉ gọi sau khi trạng thái nghiệp vụ (failed count, session, token) đã được lưu.
    /// </summary>
    private async Task TryRecordLoginHistoryAsync(
        Guid userId,
        Guid? sessionId,
        string? ipAddress,
        string? userAgent,
        bool isSuccess,
        string? failureReason)
    {
        try
        {
            var ip = string.IsNullOrWhiteSpace(ipAddress) ? "unknown" : ipAddress;
            var ua = userAgent is { Length: > MaxUserAgentLength }
                ? userAgent[..MaxUserAgentLength]
                : userAgent;

            var historyResult = LoginHistory.Create(
                userId, sessionId, ip, ua, isSuccess, failureReason);

            if (historyResult.IsFailure)
            {
                await _auditLogger.LogAsync(
                    "LOGIN_HISTORY_INVALID",
                    $"Cannot create login history: {historyResult.Error.Code}",
                    ipAddress,
                    userId);
                return;
            }

            // CancellationToken.None: client ngắt kết nối không được làm mất bản ghi bảo mật.
            await _loginHistoryRepository.AddAsync(historyResult.Value, CancellationToken.None);
            await _unitOfWork.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            await _auditLogger.LogAsync(
                "LOGIN_HISTORY_SAVE_FAILED",
                $"Failed to persist login history: {ex.GetType().Name}",
                ipAddress,
                userId);
        }
    }
}