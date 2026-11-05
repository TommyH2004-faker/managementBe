using EnterpriseTaskManagement.Application.Features.ActivityLogs.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ActivityLogs.Queries.GetActivityLogStats;

public sealed class GetActivityLogStatsQueryHandler
    : IRequestHandler<GetActivityLogStatsQuery, Result<ActivityLogStatsDto>>
{
    private readonly IActivityLogRepository _repository;

    public GetActivityLogStatsQueryHandler(IActivityLogRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<ActivityLogStatsDto>> Handle(
        GetActivityLogStatsQuery request,
        CancellationToken cancellationToken)
    {
        var result = await _repository.GetStatsAsync(
            request.FromDate,
            request.ToDate,
            cancellationToken);

        return Result.Success(result);
    }
}