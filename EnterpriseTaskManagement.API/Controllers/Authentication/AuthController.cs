using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Features.Auth.ChangePassword;
using EnterpriseTaskManagement.Application.Features.Auth.CheckAvailability;
using EnterpriseTaskManagement.Application.Features.Auth.ForgotPassword;
using EnterpriseTaskManagement.Application.Features.Auth.Login;
using EnterpriseTaskManagement.Application.Features.Auth.Logout;
using EnterpriseTaskManagement.Application.Features.Auth.LogoutAll;
using EnterpriseTaskManagement.Application.Features.Auth.Refresh;
using EnterpriseTaskManagement.Application.Features.Auth.ResendVerification;
using EnterpriseTaskManagement.Application.Features.Auth.ResetPassword;
using EnterpriseTaskManagement.Application.Features.Auth.VerifyEmail;
using EnterpriseTaskManagement.Application.Features.Users.Command.CreateUser;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EnterpriseTaskManagement.API.Controllers;

[Route("auth")]
[Authorize]
public sealed class AuthController : ApiController
{
    private const string RefreshTokenCookie = "refresh_token";
    private const string XsrfTokenCookie = "XSRF-TOKEN";

    private readonly IMediator _mediator;
    private readonly IConfiguration _configuration;
    private readonly ICurrentUser _currentUserService;
    private readonly IJwtProvider _jwtProvider;
    private readonly IWebHostEnvironment _environment;

    public AuthController(
        IMediator mediator,
        IConfiguration configuration,
        ICurrentUser currentUserService,
        IJwtProvider jwtProvider,
        IWebHostEnvironment environment)
    {
        _mediator = mediator;
        _configuration = configuration;
        _currentUserService = currentUserService;
        _jwtProvider = jwtProvider;
        _environment = environment;
    }

    // ------------------------------------------------------------
    // Cookie helpers: set và delete PHẢI dùng cùng thuộc tính
    // (Path, Domain, SameSite, Secure, HttpOnly) để trình duyệt xóa đúng cookie.
    // ------------------------------------------------------------

    private DateTimeOffset RefreshCookieExpiry() =>
        DateTimeOffset.UtcNow.AddDays(
            int.Parse(_configuration["JwtOptions:RefreshTokenExpirationInDays"] ?? "7"));

    private bool ShouldUseSecureCookie() =>
        Request.IsHttps || !_environment.IsDevelopment();

    private string? ConfiguredCookieDomain()
    {
        var domain = _configuration["JwtOptions:CookieDomain"]?.Trim();
        return string.IsNullOrWhiteSpace(domain) ? null : domain;
    }

    private CookieOptions RefreshCookieOptions(DateTimeOffset? expires = null)
    {
        var options = new CookieOptions
        {
            HttpOnly = true,
            Secure = ShouldUseSecureCookie(),
            SameSite = SameSiteMode.Strict,
            Path = "/",
            Expires = expires
        };

        var domain = ConfiguredCookieDomain();
        if (domain is not null)
        {
            options.Domain = domain;
        }

        return options;
    }

    private CookieOptions XsrfCookieOptions(DateTimeOffset? expires = null)
    {
        var options = new CookieOptions
        {
            HttpOnly = false,
            Secure = ShouldUseSecureCookie(),
            SameSite = SameSiteMode.Strict,
            Path = "/",
            Expires = expires
        };

        var domain = ConfiguredCookieDomain();
        if (domain is not null)
        {
            options.Domain = domain;
        }

        return options;
    }

    private void DeleteAuthCookies()
    {
        Response.Cookies.Delete(RefreshTokenCookie, RefreshCookieOptions());
        Response.Cookies.Delete(XsrfTokenCookie, XsrfCookieOptions());
    }

    /// <summary>
    /// Kiểm tra chống CSRF bằng Origin + Sec-Fetch-Site cho các endpoint sử dụng HttpOnly Cookie
    /// (/auth/refresh, /auth/logout).
    /// Khi thiếu header Origin, chỉ chấp nhận nếu Sec-Fetch-Site là same-origin hoặc same-site.
    /// </summary>
    private bool IsTrustedCookieRequestOrigin()
    {
        var secFetchSite = Request.Headers["Sec-Fetch-Site"].FirstOrDefault()?.Trim();
        if (string.Equals(secFetchSite, "cross-site", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var originHeader = Request.Headers.Origin.FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(originHeader))
        {
            if (string.Equals(originHeader, "null", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var candidateOrigin = originHeader.Trim().TrimEnd('/');
            var allowedOrigins = GetAllowedOrigins();
            return allowedOrigins.Contains(candidateOrigin);
        }

        return string.Equals(secFetchSite, "same-origin", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(secFetchSite, "same-site", StringComparison.OrdinalIgnoreCase);
    }

    private HashSet<string> GetAllowedOrigins()
    {
        var configured = _configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? Array.Empty<string>();

        var frontendBaseUrl = _configuration["AppUrls:FrontendBaseUrl"];
        var backendBaseUrl = _configuration["AppUrls:BackendBaseUrl"];

        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in configured)
        {
            if (!string.IsNullOrWhiteSpace(item))
                set.Add(item.Trim().TrimEnd('/'));
        }

        if (!string.IsNullOrWhiteSpace(frontendBaseUrl))
            set.Add(frontendBaseUrl.Trim().TrimEnd('/'));

        if (!string.IsNullOrWhiteSpace(backendBaseUrl))
            set.Add(backendBaseUrl.Trim().TrimEnd('/'));

        if (Request.Host.HasValue)
        {
            var scheme = string.IsNullOrWhiteSpace(Request.Scheme) ? "https" : Request.Scheme;
            set.Add($"{scheme}://{Request.Host.Value}".TrimEnd('/'));
        }

        if (_environment.IsDevelopment())
        {
            set.Add("http://localhost:5173");
            set.Add("http://localhost:3000");
        }

        return set;
    }

    private (Guid? UserId, Guid? SessionToken) ResolveIdentityForLogout()
    {
        if (_currentUserService.UserId is Guid activeUserId &&
            activeUserId != Guid.Empty &&
            _currentUserService.SessionToken is Guid activeSessionToken &&
            activeSessionToken != Guid.Empty)
        {
            return (activeUserId, activeSessionToken);
        }

        var authHeader = Request.Headers.Authorization.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authHeader) ||
            !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return (_currentUserService.UserId, _currentUserService.SessionToken);
        }

        var rawToken = authHeader["Bearer ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return (null, null);
        }

        // Xác thực chữ ký + issuer + audience của JWT ngay cả khi đã hết hạn (ValidateLifetime = false)
        var principal = _jwtProvider.GetPrincipalFromExpiredToken(rawToken);
        if (principal is null)
        {
            return (null, null);
        }

        var subValue = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                       ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var sessionTokenValue = principal.FindFirst("session_token")?.Value;

        var parsedUserId = Guid.TryParse(subValue, out var uid) ? uid : (Guid?)null;
        var parsedSessionToken = Guid.TryParse(sessionTokenValue, out var st) ? st : (Guid?)null;

        return (parsedUserId, parsedSessionToken);
    }

    // ------------------------------------------------------------

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> Login(
        [FromBody] LoginCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);

        if (!result.IsSuccess)
        {
            // Chống dò tài khoản đã xóa (User Enumeration): trả thông báo xác thực chung 401
            if (result.Error.Code == UserErrors.UserDeleted.Code)
            {
                return HandleResult(
                    EnterpriseTaskManagement.Domain.Common.Results.Result.Failure<LoginResponse>(
                        UserErrors.InvalidCredentials));
            }

            return HandleResult(result);
        }

        var login = result.Value!;
        var expires = RefreshCookieExpiry();

        Response.Cookies.Append(
            RefreshTokenCookie,
            login.RawRefreshToken ?? string.Empty,
            RefreshCookieOptions(expires));

        Response.Cookies.Append(
            XsrfTokenCookie,
            login.AntiCsrfToken,
            XsrfCookieOptions(expires));

        // Tuyệt đối không trả RawRefreshToken trong response body
        var responseData = new
        {
            AccessToken = login.AccessToken,
            AccessTokenExpiresAt = login.AccessTokenExpiresAt,
            AntiCsrfToken = login.AntiCsrfToken,
            Roles = login.Roles,
            Permissions = login.Permissions,
            MustChangePassword = login.MustChangePassword
        };

        return Ok(new
        {
            isSuccess = true,
            statusCode = StatusCodes.Status200OK,
            message = "Đăng nhập thành công.",
            data = responseData,
            errors = Array.Empty<string>()
        });
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-refresh")]
    public async Task<IActionResult> RefreshToken(
        [FromBody] RefreshTokenRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsTrustedCookieRequestOrigin())
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                isSuccess = false,
                statusCode = StatusCodes.Status403Forbidden,
                code = "Auth.UntrustedOrigin",
                message = "Cross-origin refresh request is not allowed."
            });
        }

        var refreshToken = Request.Cookies[RefreshTokenCookie];

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return Unauthorized(new
            {
                isSuccess = false,
                statusCode = StatusCodes.Status401Unauthorized,
                code = "Auth.InvalidRefreshToken",
                errorCode = "Auth.InvalidRefreshToken",
                message = "Refresh token is missing."
            });
        }

        var command = new RefreshTokenCommand(
            refreshToken,
            request?.AccessToken);

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            // 401 trên /auth/refresh KHÔNG xóa cookie (tránh làm mất cookie mới nếu nhiều request đua nhau);
            // cookie chỉ bị xóa chủ động tại /auth/logout.
            return Unauthorized(new
            {
                isSuccess = false,
                statusCode = StatusCodes.Status401Unauthorized,
                code = result.Error.Code,
                errorCode = result.Error.Code,
                message = result.Error.Description
            });
        }

        Response.Cookies.Append(
            RefreshTokenCookie,
            result.Value.RawRefreshToken,
            RefreshCookieOptions(RefreshCookieExpiry()));

        // Không trả RawRefreshToken trong body
        return Ok(new
        {
            accessToken = result.Value.AccessToken,
            accessTokenExpiresAt = result.Value.AccessTokenExpiresAt,
            roles = result.Value.Roles,
            permissions = result.Value.Permissions,
            mustChangePassword = result.Value.MustChangePassword
        });
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-refresh")]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsTrustedCookieRequestOrigin())
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                isSuccess = false,
                statusCode = StatusCodes.Status403Forbidden,
                code = "Auth.UntrustedOrigin",
                message = "Cross-origin logout request is not allowed."
            });
        }

        var refreshToken = Request.Cookies[RefreshTokenCookie];
        var (userId, sessionToken) = ResolveIdentityForLogout();

        var command = new LogoutSingleDeviceCommand(
            userId,
            sessionToken,
            refreshToken,
            request?.Reason);

        var result = await _mediator.Send(command, cancellationToken);

        // Dù kết quả thế nào, thiết bị hiện tại cũng phải được xóa cookie bằng đúng thuộc tính đã tạo.
        DeleteAuthCookies();

        if (!result.IsSuccess)
        {
            return HandleResult(result);
        }

        return Ok(new
        {
            isSuccess = true,
            statusCode = StatusCodes.Status200OK,
            message = "Đăng xuất thành công."
        });
    }

    /// <summary>
    /// Logout user from all devices. UserId is extracted from JWT.
    /// </summary>
    [HttpPost("logout-all-devices")]
    [Authorize]
    [Authorize(Policy = PermissionConstants.Auth.RevokeSession)]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> LogoutAllDevices(
        [FromBody] LogoutAllDevicesRequest? request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not Guid userId ||
            userId == Guid.Empty)
        {
            DeleteAuthCookies();
            return Unauthorized(new
            {
                message = "User not authenticated"
            });
        }

        var command = new LogoutAllDevicesCommand(
            userId,
            request?.Reason);

        var result = await _mediator.Send(command, cancellationToken);

        DeleteAuthCookies();

        if (!result.IsSuccess)
        {
            return HandleResult(result);
        }

        return Ok(new
        {
            isSuccess = true,
            statusCode = StatusCodes.Status200OK,
            message = "Đã đăng xuất khỏi tất cả thiết bị thành công."
        });
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-email")]
    public async Task<IActionResult> Register(
        [FromBody] CreateUserCommand command,
        CancellationToken cancellationToken)
    {
        if (!_configuration.GetValue<bool>("Security:AllowSelfRegistration"))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                isSuccess = false,
                statusCode = StatusCodes.Status403Forbidden,
                code = "Auth.SelfRegistrationDisabled",
                message = "Tính năng tự đăng ký hiện đang tắt. Vui lòng liên hệ quản trị viên để được cấp tài khoản."
            });
        }

        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("public-config")]
    [HttpGet("/api/auth/public-config")]
    [AllowAnonymous]
    public IActionResult GetPublicConfig()
    {
        return Ok(new
        {
            allowSelfRegistration = _configuration.GetValue<bool>("Security:AllowSelfRegistration")
        });
    }

    [HttpGet("public-departments")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublicDepartments(
        [FromServices] EnterpriseTaskManagement.Application.Repositories.IDepartmentRepository departmentRepository,
        CancellationToken cancellationToken)
    {
        if (!_configuration.GetValue<bool>("Security:AllowSelfRegistration"))
        {
            return Ok(Array.Empty<object>());
        }

        var departments = await departmentRepository.GetPagedAsync(
            d => d.IsActive && !d.IsDeleted,
            0,
            200,
            d => d.Name,
            true,
            cancellationToken);

        return Ok(departments.Select(d => new
        {
            id = d.Id,
            code = d.Code,
            name = d.Name
        }));
    }

    [HttpGet("check-availability")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-refresh")]
    public async Task<IActionResult> CheckRegistrationAvailability(
        [FromQuery] string? username,
        [FromQuery] string? email,
        CancellationToken cancellationToken)
    {
        if (!_configuration.GetValue<bool>("Security:AllowSelfRegistration"))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                isSuccess = false,
                statusCode = StatusCodes.Status403Forbidden,
                code = "Auth.SelfRegistrationDisabled",
                message = "Tính năng tự đăng ký hiện đang tắt."
            });
        }

        var result = await _mediator.Send(
            new CheckRegistrationAvailabilityQuery(username, email),
            cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("verify-email")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> VerifyEmail(
        [FromQuery] string email,
        [FromQuery] string code,
        CancellationToken cancellationToken)
    {
        var command = new VerifyEmailCommand(email, code);
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("resend-verification")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-email")]
    public async Task<IActionResult> ResendVerification(
        [FromBody] ResendVerificationCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-email")]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("change-password")]
    [Authorize(Policy = PermissionConstants.Auth.ChangePassword)]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }
}
