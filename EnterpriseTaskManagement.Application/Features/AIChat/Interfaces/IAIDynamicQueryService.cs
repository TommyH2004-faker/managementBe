
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;


public interface IAIDynamicQueryService
{
    Task<AIQueryExecutionResult> ExecuteAsync(
        AIQueryPlan plan,
        AIDataScope scope,
        CancellationToken cancellationToken = default);
}