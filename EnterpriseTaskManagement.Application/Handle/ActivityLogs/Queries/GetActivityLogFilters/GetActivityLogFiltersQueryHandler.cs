using EnterpriseTaskManagement.Application.Features.ActivityLogs.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ActivityLogs.Queries.GetActivityLogFilters;

public sealed class GetActivityLogFiltersQueryHandler
    : IRequestHandler<GetActivityLogFiltersQuery, Result<ActivityLogFilterOptionsDto>>
{
    private readonly IActivityLogRepository _repository;

    public GetActivityLogFiltersQueryHandler(IActivityLogRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<ActivityLogFilterOptionsDto>> Handle(
        GetActivityLogFiltersQuery request,
        CancellationToken cancellationToken)
    {
        var result = await _repository.GetFilterOptionsAsync(cancellationToken);

        return Result.Success(result);
    }
}