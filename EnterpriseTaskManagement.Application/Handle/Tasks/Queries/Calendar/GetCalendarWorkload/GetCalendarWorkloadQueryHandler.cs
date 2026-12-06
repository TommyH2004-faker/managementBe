using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar.GetCalendarWorkload;

public sealed record GetCalendarWorkloadQuery(
    DateTime StartDate,
    DateTime EndDate,
    Guid? ProjectId = null,
    Domain.Enums.TaskManagementEnum.TaskStatus? Status = null,
    TaskPriority? Priority = null
) : IRequest<Result<CalendarWorkloadResponseDto>>;

public sealed class GetCalendarWorkloadQueryHandler
    : IRequestHandler<GetCalendarWorkloadQuery, Result<CalendarWorkloadResponseDto>>
{
    private readonly ICalendarRepository _calendarRepository;
    private readonly ICurrentUser _currentUser;

    public GetCalendarWorkloadQueryHandler(
        ICalendarRepository calendarRepository,
        ICurrentUser currentUser)
    {
        _calendarRepository = calendarRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<CalendarWorkloadResponseDto>> Handle(
        GetCalendarWorkloadQuery request,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure<CalendarWorkloadResponseDto>(CommonErrors.Unauthorized);

        if (!_currentUser.IsAdmin)
            return Result.Failure<CalendarWorkloadResponseDto>(CalendarScopeGuard.ForbiddenWorkloadError);

        var options = new CalendarFilterOptions(
            Scope: "all",
            ProjectId: request.ProjectId,
            AssigneeId: null,
            Status: request.Status,
            Priority: request.Priority,
            IncludeCreatedByMe: false,
            UnassignedOnly: false,
            IsAdmin: true);

        var workload = await _calendarRepository.GetWorkloadAsync(
            request.StartDate,
            request.EndDate,
            currentUserId.Value,
            options,
            cancellationToken);

        return Result.Success(workload);
    }
}
