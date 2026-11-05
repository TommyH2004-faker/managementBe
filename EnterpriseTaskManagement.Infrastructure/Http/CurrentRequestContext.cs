
using EnterpriseTaskManagement.Application.Abstractions.Http;
using Microsoft.AspNetCore.Http;

namespace EnterpriseTaskManagement.Infrastructure.Http;

public sealed class CurrentRequestContext : ICurrentRequestContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentRequestContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string IpAddress
    {
        get
        {
            var context = _httpContextAccessor.HttpContext;

            return context?.Connection.RemoteIpAddress?.ToString()
                   ?? "Unknown";
        }
    }

    public string UserAgent
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?
                .Request.Headers.UserAgent.ToString();

            return string.IsNullOrWhiteSpace(value)
                ? "Unknown"
                : value;
        }
    }
}
