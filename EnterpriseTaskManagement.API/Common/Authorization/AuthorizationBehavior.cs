using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Http;
using System.Reflection;

namespace EnterpriseTaskManagement.API.Common.Authorization;

public sealed class AuthorizationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IPermissionChecker _permissionChecker;

    public AuthorizationBehavior(IHttpContextAccessor httpContextAccessor, IPermissionChecker permissionChecker)
    {
        _httpContextAccessor = httpContextAccessor;
        _permissionChecker = permissionChecker;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        Console.WriteLine("Handling authorization for request: " + request.GetType().Name);
        var attrs = Attribute.GetCustomAttributes(request.GetType(), typeof(EnterpriseTaskManagement.Application.Common.Authorization.AuthorizePermissionAttribute))
            .OfType<EnterpriseTaskManagement.Application.Common.Authorization.AuthorizePermissionAttribute>()
            .ToArray();

        if (attrs.Length == 0)
            return await next();

        var user = _httpContextAccessor.HttpContext?.User;
        if (user == null || !user.Identity?.IsAuthenticated == true)
        {
            var error = new EnterpriseTaskManagement.Domain.Common.Results.Error("Auth.Unauthorized", "Unauthorized", ErrorType.Unauthorized);
            return CreateFailureResponse<TResponse>(error);
        }

        foreach (var attr in attrs)
        {
            var ok = await _permissionChecker.HasPermissionAsync(user, attr.Permission);
            if (!ok)
            {
                var error = new EnterpriseTaskManagement.Domain.Common.Results.Error("Auth.Forbidden", "Forbidden", ErrorType.Forbidden);
                return CreateFailureResponse<TResponse>(error);
            }
        }

        return await next();
    }

    private static T CreateFailureResponse<T>(EnterpriseTaskManagement.Domain.Common.Results.Error error)
    {
        var responseType = typeof(T);

        // Non-generic Result
        if (responseType == typeof(Result))
        {
            return (T)(object)Result.Failure(error);
        }

        // Generic Result<T>
        if (responseType.IsGenericType && responseType.GetGenericTypeDefinition() == typeof(Result<>))
        {
            var method = typeof(Result)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(m =>
                m.Name == nameof(Result.Failure) &&
                m.IsGenericMethodDefinition &&
                m.GetParameters().Length == 1 &&
                m.GetParameters()[0].ParameterType == typeof(Error));

        var genericArg = responseType.GetGenericArguments()[0];
        var generic = method.MakeGenericMethod(genericArg);
        var resultObj = generic.Invoke(null, new object[] { error });

        return (T)resultObj!;
        }

        // Fallback: return default(T)
        return default!;
    }
}
