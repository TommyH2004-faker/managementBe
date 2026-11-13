
using EnterpriseTaskManagement.Application.Features.Auth.Login;
using EnterpriseTaskManagement.Application.Features.Users.Command.CreateUser;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using EnterpriseTaskManagement.Domain.Common.Results;
using Microsoft.Extensions.Configuration;
using EnterpriseTaskManagement.Application.Features.Auth.Logout;
using EnterpriseTaskManagement.Application.Features.Auth.LogoutAll;
using EnterpriseTaskManagement.Application.Features.Auth.VerifyEmail;
using EnterpriseTaskManagement.Application.Features.Auth.ForgotPassword;
using EnterpriseTaskManagement.Application.Features.Auth.ChangePassword;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.Auth.Refresh;
using Microsoft.AspNetCore.RateLimiting;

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

    public AuthController(
        IMediator mediator,
        IConfiguration configuration,
        ICurrentUser currentUserService)
    {
        _mediator = mediator;
        _currentUserService = currentUserService;
        _configuration = configuration;
    }

    // ------------------------------------------------------------
    // Cookie helpers: set và delete PHẢI dùng cùng thuộc tính,
    // nếu không trình duyệt có thể không xóa được cookie.
    // ------------------------------------------------------------

    private DateTimeOffset RefreshCookieExpiry() =>
        DateTimeOffset.UtcNow.AddDays(
            int.Parse(_configuration["JwtOptions:RefreshTokenExpirationInDays"] ?? "7"));

    private static CookieOptions RefreshCookieOptions(DateTimeOffset? expires = null) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        Expires = expires
    };

    private static CookieOptions XsrfCookieOptions(DateTimeOffset? expires = null) => new()
    {
        HttpOnly = false,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        Expires = expires
    };

    private void DeleteAuthCookies()
    {
        Response.Cookies.Delete(RefreshTokenCookie, RefreshCookieOptions());
        Response.Cookies.Delete(XsrfTokenCookie, XsrfCookieOptions());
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
            return HandleResult(result);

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
            message = "Success",
            data = responseData,
            errors = Array.Empty<string>()
        });
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> RefreshToken(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[RefreshTokenCookie];

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return Unauthorized(new
            {
                errorCode = "Auth.InvalidRefreshToken",
                message = "Refresh token is missing."
            });
        }

        if (request is null ||
            string.IsNullOrWhiteSpace(request.AccessToken))
        {
            return BadRequest(new
            {
                message = "Access token is required."
            });
        }

        var command = new RefreshTokenCommand(
            request.AccessToken,
            refreshToken);

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            // Refresh thất bại (session bị revoke, token hết hạn...):
            // xóa cookie để client không thử lại vô ích.
            DeleteAuthCookies();

            return Unauthorized(new
            {
                errorCode = result.Error.Code,
                message = result.Error.Description
            });
        }

        Response.Cookies.Append(
            RefreshTokenCookie,
            result.Value.RawRefreshToken,
            RefreshCookieOptions(RefreshCookieExpiry()));

        return Ok(new
        {
            accessToken = result.Value.AccessToken,
            accessTokenExpiresAt = result.Value.AccessTokenExpiresAt
        });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest? request,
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

        if (_currentUserService.SessionToken is not Guid sessionToken ||
            sessionToken == Guid.Empty)
        {
            DeleteAuthCookies();
            return Unauthorized(new
            {
                message = "Session not found in access token"
            });
        }

        var command = new LogoutSingleDeviceCommand(
            userId,
            sessionToken,
            request?.Reason);

        var result = await _mediator.Send(command, cancellationToken);

        // Dù kết quả thế nào, thiết bị này cũng phải bị xóa cookie.
        DeleteAuthCookies();

        if (!result.IsSuccess)
        {
            return BadRequest(new
            {
                error = result.Error
            });
        }

        return Ok(new
        {
            message = "Logged out successfully"
        });
    }

    /// <summary>
    /// Logout user from all devices. UserId is extracted from JWT.
    /// </summary>
    [HttpPost("logout-all-devices")]
    [Authorize]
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
            return BadRequest(new
            {
                error = result.Error
            });
        }

        return Ok(new
        {
            message = "Logged out from all devices successfully"
        });
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-email")]
    public async Task<IActionResult> Register(
        [FromBody] CreateUserCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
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

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }
}