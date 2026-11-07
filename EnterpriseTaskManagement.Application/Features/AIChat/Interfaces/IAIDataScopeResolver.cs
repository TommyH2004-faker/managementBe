using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;

public interface IAIDataScopeResolver
{
    Task<AIDataScope> ResolveAsync(
        CancellationToken cancellationToken = default);
}