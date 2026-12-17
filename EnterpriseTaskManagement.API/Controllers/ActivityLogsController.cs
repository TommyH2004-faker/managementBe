using EnterpriseTaskManagement.API.Controllers;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Features.ActivityLogs.Queries.GetActivityLogFilters;
using EnterpriseTaskManagement.Application.Features.ActivityLogs.Queries.GetActivityLogStats;
using EnterpriseTaskManagement.Application.Features.ActivityLogs.Queries.GetActivityLogUnreadCount;
using EnterpriseTaskManagement.Application.Features.ActivityLogs.Queries.GetActivityLogs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

[Route("api/v1/activity-logs")]
[Authorize]
[Authorize(Policy = PermissionConstants.AuditLog.View)]
public sealed class ActivityLogsController : ApiController
{
    private readonly IMediator _mediator;

    public ActivityLogsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Lấy danh sách Activity Logs có tìm kiếm, lọc, phân trang và sắp xếp.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetActivityLogs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? activityType = null,
        [FromQuery] Guid? employeeId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string? sortBy = "CreatedAt",
        [FromQuery] string? sortDirection = "desc",
        CancellationToken cancellationToken = default)
    {
        var query = new GetActivityLogsQuery(
            Page: page,
            PageSize: pageSize,
            Search: search,
            ActivityType: activityType,
            EmployeeId: employeeId,
            FromDate: fromDate,
            ToDate: toDate,
            SortBy: sortBy,
            SortDirection: sortDirection);

        var result = await _mediator.Send(query, cancellationToken);

        return HandleResult(result);
    }

    /// <summary>
    /// Lấy thống kê Activity Logs trong khoảng thời gian được chọn.
    /// </summary>
    [HttpGet("stats")]
    public async Task<IActionResult> GetActivityLogStats(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = new GetActivityLogStatsQuery(
            FromDate: fromDate,
            ToDate: toDate);

        var result = await _mediator.Send(query, cancellationToken);

        return HandleResult(result);
    }

    /// <summary>
    /// Lấy danh sách loại hoạt động và nhân viên dùng cho bộ lọc.
    /// </summary>
    [HttpGet("filters")]
    public async Task<IActionResult> GetActivityLogFilters(
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetActivityLogFiltersQuery(),
            cancellationToken);

        return HandleResult(result);
    }

    /// <summary>
    /// Đếm số hoạt động mới (thuộc phạm vi người dùng, không tính hành động của chính mình) kể từ mốc thời gian since.
    /// </summary>
    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(
        [FromQuery] DateTime? since = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetActivityLogUnreadCountQuery(since),
            cancellationToken);

        return HandleResult(result);
    }
}