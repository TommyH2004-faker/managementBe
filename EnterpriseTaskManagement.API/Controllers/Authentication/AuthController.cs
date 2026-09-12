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

namespace EnterpriseTaskManagement.API.Controllers;

[Route("auth")]
public sealed class AuthController : ApiController
{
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

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);

        if (!result.IsSuccess)
            return HandleResult(result);

        var login = result.Value!;

        var refreshCookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(int.Parse(_configuration["JwtOptions:RefreshTokenExpirationInDays"] ?? "7"))
        };

        Response.Cookies.Append("refresh_token", login.RawRefreshToken ?? string.Empty, refreshCookieOptions);

        var xsrfOptions = new CookieOptions
        {
            HttpOnly = false,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(int.Parse(_configuration["JwtOptions:RefreshTokenExpirationInDays"] ?? "7"))
        };

        Response.Cookies.Append("XSRF-TOKEN", login.AntiCsrfToken, xsrfOptions);

    

        // Return response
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
    public async Task<IActionResult> RefreshToken(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var refreshToken =
            Request.Cookies["refresh_token"];

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return Unauthorized(new
            {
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

        var result = await _mediator.Send(
            command,
            cancellationToken);

        if (result.IsFailure)
        {
            return Unauthorized(new
            {
                errorCode = result.Error.Code,
                message = result.Error.Description
            });
        }

        Response.Cookies.Append(
            "refresh_token",
            result.Value.RawRefreshToken,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTimeOffset.UtcNow.AddDays(7)
            });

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
            return Unauthorized(new
            {
                message = "User not authenticated"
            });
        }

        if (_currentUserService.SessionToken is not Guid sessionToken ||
            sessionToken == Guid.Empty)
        {
            return Unauthorized(new
            {
                message = "Session not found in access token"
            });
        }

        var command = new LogoutSingleDeviceCommand(
            userId,
            sessionToken,
            request?.Reason);

        var result = await _mediator.Send(
            command,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return BadRequest(new
            {
                error = result.Error
            });
        }

        Response.Cookies.Delete("refresh_token");
        Response.Cookies.Delete("session_token");

        return Ok(new
        {
            message = "Logged out successfully"
        });
    }


    /// <summary>
    /// Logout user from all devices.
    /// UserId is extracted from JWT.
    /// </summary>
    [HttpPost("logout-all-devices")]
    [Authorize]
    public async Task<IActionResult> LogoutAllDevices(
        [FromBody] LogoutAllDevicesRequest? request,
        CancellationToken cancellationToken)
    {
        // Lấy UserId trực tiếp từ JWT
        if (_currentUserService.UserId is not Guid userId ||
            userId == Guid.Empty)
        {
            return Unauthorized(new
            {
                message = "User not authenticated"
            });
        }

        // Logout tất cả session của user
        var command = new LogoutAllDevicesCommand(
            userId,
            request?.Reason);

        var result = await _mediator.Send(
            command,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return BadRequest(new
            {
                error = result.Error
            });
        }

        // Xóa cookies trên device hiện tại
        Response.Cookies.Delete("refresh_token");
        Response.Cookies.Delete("session_token");

        return Ok(new
        {
            message = "Logged out from all devices successfully"
        });
    }
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] CreateUserCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }
    [HttpGet("verify-email")]
    public async Task<IActionResult> VerifyEmail(
        [FromQuery] string email,
        [FromQuery] string code,
        CancellationToken cancellationToken)
    {
        var command = new VerifyEmailCommand(
            email,
            code);

        var result = await _mediator.Send(
            command,
            cancellationToken);

        return HandleResult(result);
    }
    [HttpPost("forgot-password")]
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