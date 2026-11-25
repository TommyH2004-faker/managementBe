using EnterpriseTaskManagement.Application.Features.ActivityLogs.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ActivityLogs.Queries.GetActivityLogUnreadCount;

public sealed class GetActivityLogUnreadCountQueryHandler
    : IRequestHandler<GetActivityLogUnreadCountQuery, Result<ActivityLogUnreadCountDto>>
{
    private readonly IActivityLogRepository _repository;

    public GetActivityLogUnreadCountQueryHandler(IActivityLogRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<ActivityLogUnreadCountDto>> Handle(
        GetActivityLogUnreadCountQuery request,
        CancellationToken cancellationToken)
    {
        var result = await _repository.GetUnreadCountAsync(
            request.Since,
            cancellationToken);

        return Result.Success(result);
    }
}
