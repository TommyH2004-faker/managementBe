using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EnterpriseTaskManagement.API.Common.Authorization;

public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}

public sealed class PermissionPolicyProvider : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider _fallback;

    public PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
    {
        _fallback = new DefaultAuthorizationPolicyProvider(options);
    }

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync()
        => _fallback.GetDefaultPolicyAsync();

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync()
        => _fallback.GetFallbackPolicyAsync();

    public async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        var existing = await _fallback.GetPolicyAsync(policyName);
        if (existing is not null)
            return existing;

        // Mọi policy có dạng "MODULE.ACTION" (vd: PROJECT_MEMBER.REMOVE, TASK.CREATE) được ánh xạ sang PermissionRequirement
        if (policyName.Contains('.', StringComparison.Ordinal))
        {
            var policy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(policyName))
                .Build();
            return policy;
        }

        return null;
    }
}

public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public PermissionAuthorizationHandler(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (context.User?.Identity?.IsAuthenticated != true)
            return;

        using var scope = _scopeFactory.CreateScope();
        var checker = scope.ServiceProvider.GetRequiredService<IPermissionChecker>();
        if (await checker.HasPermissionAsync(context.User, requirement.Permission))
        {
            context.Succeed(requirement);
        }
    }
}

/// <summary>
/// Chuẩn hóa phản hồi JSON khi middleware phân quyền từ chối (401 / 403),
/// trả về chính xác quyền hoặc vai trò còn thiếu thay vì body rỗng mặc định của ASP.NET Core.
/// </summary>
public sealed class CustomAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden)
        {
            var requiredPermissions = policy.Requirements
                .OfType<PermissionRequirement>()
                .Select(r => r.Permission)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var requiredRoles = policy.Requirements
                .OfType<RolesAuthorizationRequirement>()
                .SelectMany(r => r.AllowedRoles)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            string message;
            string detail;

            if (requiredPermissions.Length > 0)
            {
                var permText = string.Join(", ", requiredPermissions);
                message = $"Bạn không có quyền truy cập chức năng này (yêu cầu quyền: {permText}).";
                detail = $"Tài khoản hiện tại chưa được cấp quyền '{permText}'. Vui lòng liên hệ quản trị viên nếu bạn cần được cấp quyền.";
            }
            else if (requiredRoles.Length > 0)
            {
                var roleText = string.Join(", ", requiredRoles);
                message = $"Bạn không có quyền truy cập chức năng này (yêu cầu vai trò: {roleText}).";
                detail = $"Chức năng này chỉ dành cho các vai trò: {roleText}. Vui lòng liên hệ quản trị viên để biết thêm chi tiết.";
            }
            else
            {
                message = "Bạn không có quyền truy cập tài nguyên hoặc thực hiện thao tác này.";
                detail = "Tài khoản của bạn không đáp ứng điều kiện phân quyền của hệ thống.";
            }

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json; charset=utf-8";

            await context.Response.WriteAsJsonAsync(new
            {
                isSuccess = false,
                statusCode = StatusCodes.Status403Forbidden,
                code = "Auth.Forbidden",
                message,
                detail,
                path = context.Request.Path.Value,
                traceId = context.TraceIdentifier
            });
            return;
        }

        if (authorizeResult.Challenged)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json; charset=utf-8";

            await context.Response.WriteAsJsonAsync(new
            {
                isSuccess = false,
                statusCode = StatusCodes.Status401Unauthorized,
                code = "Auth.Unauthorized",
                message = "Phiên đăng nhập chưa được xác thực hoặc đã hết hạn. Vui lòng đăng nhập lại.",
                detail = "Token xác thực không tồn tại, không hợp lệ hoặc phiên đăng nhập đã bị thu hồi.",
                path = context.Request.Path.Value,
                traceId = context.TraceIdentifier
            });
            return;
        }

        await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }
}
