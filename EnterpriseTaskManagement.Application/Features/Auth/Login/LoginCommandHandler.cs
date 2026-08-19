using EnterpriseTaskManagement.Application.Abstractions.Authentication;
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
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtProvider _jwtProvider;
    private readonly ITokenFactory _tokenFactory;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfiguration _configuration;
    private readonly IAuditLogger _auditLogger;
    private readonly ICurrentRequestContext _currentRequestContext;
    public LoginCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtProvider jwtProvider,
        ITokenFactory tokenFactory,
        IUnitOfWork unitOfWork,
        IConfiguration configuration,
        ICurrentRequestContext currentRequestContext,
        IAuditLogger auditLogger)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtProvider = jwtProvider;
        _tokenFactory = tokenFactory;
        _unitOfWork = unitOfWork;
        _configuration = configuration;
        _auditLogger = auditLogger;
        _currentRequestContext = currentRequestContext;
    }

    public async Task<Result<LoginResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var ipAddress = _currentRequestContext.IpAddress;
        var userAgent = _currentRequestContext.UserAgent;
        
        // 1. Tìm user theo Username kèm Roles & Permissions (Eager Loading)
        var user = await _userRepository.GetByUsernameWithRolesAndPermissionsAsync(
            request.Username, 
            cancellationToken);

        if (user is null)
        {
            // Log failed attempt (without exposing user existence)
            await _auditLogger.LogAsync(
                "LOGIN_FAILED_NOT_FOUND",
                $"Login attempt for non-existent user: {request.Username}",
                ipAddress,
                null);

            return Result.Failure<LoginResponse>(UserErrors.InvalidCredentials);
        }

        // 2. Kiểm tra điều kiện đăng nhập (Active, Deleted, EmailVerified, LockedOut)
        var canLoginResult = user.CanLogin();
        if (canLoginResult.IsFailure)
        {
            await _auditLogger.LogAsync(
                $"LOGIN_FAILED_{canLoginResult.Error.Code.Replace(".", "_").ToUpper()}",
                $"Login failed for user: {user.Id} - Reason: {canLoginResult.Error.Description}",
                ipAddress,
                user.Id);
            
            return Result.Failure<LoginResponse>(canLoginResult.Error);
        }

        // 3. Xác thực Password
        bool isPasswordValid = _passwordHasher.Verify(request.Password, user.PasswordHash.Hash);

        if (!isPasswordValid)
        {
            user.RecordFailedLogin();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _auditLogger.LogAsync(
                "LOGIN_FAILED_WRONG_PASSWORD",
                $"Failed login - wrong password (attempt #{user.FailedLoginCount}): {user.Id}",
                ipAddress,
                user.Id);

            return Result.Failure<LoginResponse>(
                UserErrors.InvalidCredentials);
        }

        // 4. Ghi nhận Successful Login
        var loginStateResult = user.RecordSuccessfulLogin();
        if (loginStateResult.IsFailure)
        {
            return Result.Failure<LoginResponse>(loginStateResult.Error);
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

        var permissionCodes = permissions
            .Select(permission => permission.Code.ToString())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        // 6. Sinh Access Token
        string accessToken = _jwtProvider.GenerateAccessToken(user, roles, permissions);

        // 7. Tạo UserSession
        var refreshTokenExpDays = int.Parse(_configuration["JwtOptions:RefreshTokenExpirationInDays"] ?? "7");
        var sessionExpiresAt = DateTime.UtcNow.AddDays(refreshTokenExpDays);

        var sessionResult = UserSession.Create(
            user.Id,
            Guid.NewGuid().ToString("N"),
            userAgent: userAgent,
            ipAddress: ipAddress,
            expiredAt: sessionExpiresAt);

        if (sessionResult.IsFailure)
            return Result.Failure<LoginResponse>(sessionResult.Error);

        var session = sessionResult.Value;
        
        // Quản lý số lượng Session đồng thời của User
        var maxSessionsPerUser = int.Parse(_configuration["Security:MaxSessionsPerUser"] ?? "5");
        user.AddSession(session, maxSessionsPerUser);

        // 8. Sinh Refresh Token
        var refreshTokenResult = _tokenFactory.GenerateRefreshToken(
            user.Id, 
            session.Id, 
            ipAddress);

        // 9. Tạo RefreshToken Entity
        var refreshTokenEntityResult = RefreshToken.Create(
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
            session.Id,
            roleCodes,
            permissionCodes,
            refreshTokenResult.Token));
    }

   

   
}