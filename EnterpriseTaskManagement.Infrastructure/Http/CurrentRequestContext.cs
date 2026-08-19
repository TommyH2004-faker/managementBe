using EnterpriseTaskManagement.Application.Abstractions.Http;
using Microsoft.AspNetCore.Http;

namespace EnterpriseTaskManagement.Infrastructure.Http;

public sealed class CurrentRequestContext
    : ICurrentRequestContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentRequestContext(
        IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string IpAddress
    {
        get
        {
            var httpContext = _httpContextAccessor.HttpContext;

            return httpContext?.Connection.RemoteIpAddress?
                       .ToString()
                   ?? "Unknown";
        }
    }

    public string UserAgent
    {
        get
        {
            var httpContext = _httpContextAccessor.HttpContext;

            return httpContext?.Request.Headers["User-Agent"]
                       .ToString()
                   ?? "Unknown";
        }
    }
}