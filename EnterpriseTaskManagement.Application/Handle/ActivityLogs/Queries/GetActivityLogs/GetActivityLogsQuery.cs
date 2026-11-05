using EnterpriseTaskManagement.Application.Features.ActivityLogs.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ActivityLogs.Queries.GetActivityLogs;

public sealed record GetActivityLogsQuery(
    int Page = 1,
    int PageSize = 10,
    string? Search = null,
    string? ActivityType = null,
    Guid? EmployeeId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? SortBy = "CreatedAt",
    string? SortDirection = "desc")
    : IRequest<Result<ActivityLogPageDto>>;