using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Identity;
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

    public LoginCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtProvider jwtProvider,
        ITokenFactory tokenFactory,
        IUnitOfWork unitOfWork,
        IConfiguration configuration)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtProvider = jwtProvider;
        _tokenFactory = tokenFactory;
        _unitOfWork = unitOfWork;
        _configuration = configuration;
    }

    public async Task<Result<LoginResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        // 1. Tìm user theo Username kèm theo Roles & Permissions (Eager Loading)
        var user = await _userRepository.GetByUsernameWithRolesAndPermissionsAsync(request.Username, cancellationToken);

        if (user is null)
        {
            return Result.Failure<LoginResponse>(new Error("Auth.InvalidCredentials", "Invalid username or password."));
        }

        // 2. Kiểm tra trạng thái khóa (Lockout)
        if (user.IsLockedOut())
        {
            return Result.Failure<LoginResponse>(new Error("Auth.Locked", "Account is locked. Please try again later or contact admin."));
        }

        // 3. Xác thực Mật khẩu
        bool isPasswordValid = _passwordHasher.Verify(request.Password, user.PasswordHash.Hash);

        if (!isPasswordValid)
        {
            // Tăng số lần đăng nhập thất bại & lưu lại DB
            user.RecordFailedLogin();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Failure<LoginResponse>(new Error("Auth.InvalidCredentials", "Invalid username or password."));
        }

        // 4. Ghi nhận Đăng nhập thành công (reset FailedLoginCount, update LastLoginAt)
        var loginStateResult = user.RecordSuccessfulLogin();
        if (loginStateResult.IsFailure)
        {
            return Result.Failure<LoginResponse>(loginStateResult.Error);
        }

        // 5. Trích xuất Roles & Permissions của User
        var roles = user.UserRoles
            .Where(ur => !ur.IsExpired)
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
            request.IpAddress ?? "127.0.0.1",
            device: "unknown",
            browser: "unknown",
            operatingSystem: "unknown",
            userAgent: "unknown",
            expiredAt: sessionExpiresAt);

        if (sessionResult.IsFailure)
            return Result.Failure<LoginResponse>(sessionResult.Error);

        var session = sessionResult.Value;
        if (user.UserSessions is null)
            return Result.Failure<LoginResponse>(new Error("Auth.Error", "User sessions collection is null"));

        #pragma warning disable CS8604
        user.UserSessions.Add(session);
        #pragma warning restore CS8604

        // 8. Sinh Refresh Token (raw + hash)
        var refreshTokenResult = _tokenFactory.GenerateRefreshToken(user.Id, session.Id, request.IpAddress ?? "127.0.0.1");

        // 9. Tạo RefreshToken entity (store hash)
        var refreshTokenEntityResult = RefreshToken.Create(
            user.Id,
            session.Id,
            refreshTokenResult.TokenHash,
            refreshTokenResult.ExpiresAt,
            request.IpAddress ?? "127.0.0.1");

        if (refreshTokenEntityResult.IsFailure)
            return Result.Failure<LoginResponse>(refreshTokenEntityResult.Error);

        var refreshTokenEntity = refreshTokenEntityResult.Value;
        if (session.RefreshTokens is null)
            return Result.Failure<LoginResponse>(new Error("Auth.Error", "Session refresh tokens collection is null"));

        #pragma warning disable CS8604
        session.RefreshTokens.Add(refreshTokenEntity);
        #pragma warning restore CS8604

        // 10. Commit Transaction (Lưu session + refresh token)
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // 11. Trả về kết quả (gồm anti-csrf token và session id). Raw refresh token returned temporarily for controller to set cookie.
        var accessTokenExpMinutes = int.Parse(_configuration["JwtOptions:ExpirationInMinutes"] ?? "60");
        var accessTokenExpiresAt = DateTime.UtcNow.AddMinutes(accessTokenExpMinutes);

        var antiCsrfBytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(16);
        var antiCsrf = Convert.ToBase64String(antiCsrfBytes);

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