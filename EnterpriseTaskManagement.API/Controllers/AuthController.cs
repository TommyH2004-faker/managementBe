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

namespace EnterpriseTaskManagement.API.Controllers;

[Route("auth")]
public sealed class AuthController : ApiController
{
    private readonly IMediator _mediator;
    private readonly IConfiguration _configuration;

    public AuthController(
        IMediator mediator,
        IConfiguration configuration)
    {
        _mediator = mediator;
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

        // On success: set secure HttpOnly refresh cookie and anti-CSRF cookie (double-submit)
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

        // Return response WITHOUT raw refresh token in body
        var responseData = new
        {
            AccessToken = login.AccessToken,
            AccessTokenExpiresAt = login.AccessTokenExpiresAt,
            AntiCsrfToken = login.AntiCsrfToken,
            SessionId = login.SessionId,
            Roles = login.Roles,
            Permissions = login.Permissions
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
    public async Task<IActionResult> Refresh()
    {
        var rawToken = Request.Cookies["refresh_token"];
        var xsrfHeader = Request.Headers["X-XSRF-TOKEN"].FirstOrDefault();
        var ip = Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";

        var command = new EnterpriseTaskManagement.Application.Features.Auth.Refresh.RefreshCommand(
            rawToken ?? string.Empty,
            xsrfHeader ?? string.Empty,
            ip);

        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
            return HandleResult(result);

        var payload = result.Value!;

        var refreshCookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(int.Parse(_configuration["JwtOptions:RefreshTokenExpirationInDays"] ?? "7"))
        };

        Response.Cookies.Append("refresh_token", payload.RawRefreshToken ?? string.Empty, refreshCookieOptions);

        var xsrfOptions = new CookieOptions
        {
            HttpOnly = false,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(int.Parse(_configuration["JwtOptions:RefreshTokenExpirationInDays"] ?? "7"))
        };

        Response.Cookies.Append("XSRF-TOKEN", payload.AntiCsrfToken, xsrfOptions);

        return Ok(new
        {
            isSuccess = true,
            statusCode = StatusCodes.Status200OK,
            message = "Success",
            data = new
            {
                AccessToken = payload.AccessToken,
                AntiCsrfToken = payload.AntiCsrfToken,
                Roles = payload.Roles,
                Permissions = payload.Permissions
            },
            errors = Array.Empty<string>()
        });
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var rawToken = Request.Cookies["refresh_token"];
        var ip = Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";

        var command = new LogoutCommand(rawToken ?? string.Empty, ip);
        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
            return HandleResult(result);

        Response.Cookies.Delete("refresh_token");
        Response.Cookies.Delete("XSRF-TOKEN");

        return HandleResult(Result.Success());
    }

    [Authorize]
    [HttpPost("logout/all")]
    public async Task<IActionResult> LogoutAll()
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(sub) || !Guid.TryParse(sub, out var userId))
            return HandleResult(Result.Failure(new Error("Auth.Unauthorized", "Invalid user")));

        var ip = Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";

        var command = new LogoutAllCommand(userId, ip);
        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
            return HandleResult(result);

        Response.Cookies.Delete("refresh_token");
        Response.Cookies.Delete("XSRF-TOKEN");

        return HandleResult(Result.Success());
    }
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] CreateUserCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }
    
}