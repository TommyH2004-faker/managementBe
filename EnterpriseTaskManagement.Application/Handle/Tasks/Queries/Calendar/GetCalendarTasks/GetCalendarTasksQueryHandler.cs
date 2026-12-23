using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar.GetCalendarTasks;

public sealed record GetCalendarTasksQuery(
    DateTime StartDate,
    DateTime EndDate,
    string? Scope = null,
    Guid? ProjectId = null,
    Guid? AssigneeId = null,
    Domain.Enums.TaskManagementEnum.TaskStatus? Status = null,
    TaskPriority? Priority = null,
    bool? OnlyMine = null,
    bool IncludeCreatedByMe = false,
    bool UnassignedOnly = false,
    bool OverdueOnly = false
) : IRequest<Result<CalendarTasksResponseDto>>;

public sealed class GetCalendarTasksQueryHandler
    : IRequestHandler<GetCalendarTasksQuery, Result<CalendarTasksResponseDto>>
{
    private readonly ICalendarRepository _calendarRepository;
    private readonly ICurrentUser _currentUser;

    public GetCalendarTasksQueryHandler(
        ICalendarRepository calendarRepository,
        ICurrentUser currentUser)
    {
        _calendarRepository = calendarRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<CalendarTasksResponseDto>> Handle(
        GetCalendarTasksQuery request,
        CancellationToken cancellationToken)
    {
        var guardResult = await CalendarScopeGuard.ResolveAndValidateAsync(
            _currentUser,
            _calendarRepository,
            request.Scope,
            request.OnlyMine,
            request.ProjectId,
            request.AssigneeId,
            request.Status,
            request.Priority,
            request.IncludeCreatedByMe,
            request.UnassignedOnly,
            cancellationToken,
            request.OverdueOnly);

        if (guardResult.IsFailure)
            return Result.Failure<CalendarTasksResponseDto>(guardResult.Error);

        var (currentUserId, options) = guardResult.Value;

        var meta = await _calendarRepository.GetMetaAsync(currentUserId, options.IsAdmin, cancellationToken);
        var items = await _calendarRepository.GetCalendarTasksAsync(
            request.StartDate,
            request.EndDate,
            options.ProjectId,
            onlyMine: options.Scope == "mine",
            currentUserId,
            cancellationToken,
            options.IncludeCreatedByMe,
            options);

        return Result.Success(new CalendarTasksResponseDto(meta, items));
    }
}
