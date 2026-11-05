using EnterpriseTaskManagement.Application.Features.ActivityLogs.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ActivityLogs.Queries.GetActivityLogs;

public sealed class GetActivityLogsQueryHandler
    : IRequestHandler<GetActivityLogsQuery, Result<ActivityLogPageDto>>
{
    private readonly IActivityLogRepository _repository;

    public GetActivityLogsQueryHandler(IActivityLogRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<ActivityLogPageDto>> Handle(
        GetActivityLogsQuery request,
        CancellationToken cancellationToken)
    {
        var result = await _repository.GetPagedAsync(
            page: Math.Max(request.Page, 1),
            pageSize: Math.Clamp(request.PageSize, 1, 100),
            search: request.Search,
            activityType: request.ActivityType,
            employeeId: request.EmployeeId,
            fromDate: request.FromDate,
            toDate: request.ToDate,
            sortBy: request.SortBy,
            sortDirection: request.SortDirection,
            cancellationToken: cancellationToken);

        return Result.Success(result);
    }
}