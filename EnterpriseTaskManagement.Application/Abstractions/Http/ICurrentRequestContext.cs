namespace EnterpriseTaskManagement.Application.Abstractions.Http;

public interface ICurrentRequestContext
{
    string IpAddress { get; }

    string UserAgent { get; }
}